using System.Net;
using System.Net.Http.Headers;
using System.Reflection;

namespace VL.TextInterpolation.Packs;

/// <summary>A source is not where the catalog says: the host took it down or moved it.</summary>
internal sealed class SourceGoneException : Exception
{
    public SourceGoneException(string message) : base(message) { }
}

/// <summary>
/// Talks to the hosts: asks what they have (<see cref="Ask"/>) and fetches it (<see cref="Fetch"/>).
/// A download goes to a <c>.part</c> file and takes the source's place only once it is whole, so a
/// source on disk is always complete. An interrupted download picks up where it stopped, by the
/// host's version tag: if the host has changed the file since, it starts over.
/// </summary>
internal sealed class SourceDownloader
{
    private const int Attempts = 5;
    private static readonly TimeSpan Silence = TimeSpan.FromSeconds(60);

    private static readonly HttpClient Client = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = true, AutomaticDecompression = DecompressionMethods.None })
        {
            Timeout = Timeout.InfiniteTimeSpan, // a download takes as long as it takes; silence is what ends it
        };
        var version = typeof(SourceDownloader).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion?.Split('+')[0] ?? "0";
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"VL.TextInterpolation-PackBuilder/{version}");
        return client;
    }

    private readonly TimeSpan _pause;

    /// <param name="pause">How long to wait after a first failed attempt, doubling each time.</param>
    public SourceDownloader(TimeSpan? pause = null) => _pause = pause ?? TimeSpan.FromSeconds(2);

    /// <summary>What the host has now, without downloading it.</summary>
    /// <exception cref="SourceGoneException">The host says the file isn't there.</exception>
    /// <exception cref="HttpRequestException">The host couldn't be reached or refused.</exception>
    public async Task<RemoteFile> Ask(Source source, CancellationToken cancellation)
    {
        using var quiet = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        quiet.CancelAfter(Silence);
        try
        {
            using var head = new HttpRequestMessage(HttpMethod.Head, source.Url);
            using var response = await Client.SendAsync(head, HttpCompletionOption.ResponseHeadersRead, quiet.Token).ConfigureAwait(false);
            if (IsGone(response.StatusCode)) throw Gone(source, response.StatusCode);
            if (response.IsSuccessStatusCode) return Describe(response, response.Content.Headers.ContentLength);
            if (response.StatusCode is not (HttpStatusCode.MethodNotAllowed or HttpStatusCode.NotImplemented or HttpStatusCode.Forbidden))
                throw new HttpRequestException($"the host answered {(int)response.StatusCode} {response.ReasonPhrase}", null, response.StatusCode);
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            throw new HttpRequestException("the host didn't answer");
        }

        // A host that won't answer HEAD: ask for the first byte instead.
        using var get = new HttpRequestMessage(HttpMethod.Get, source.Url);
        get.Headers.Range = new RangeHeaderValue(0, 0);
        using var first = await Client.SendAsync(get, HttpCompletionOption.ResponseHeadersRead, cancellation).ConfigureAwait(false);
        if (IsGone(first.StatusCode)) throw Gone(source, first.StatusCode);
        first.EnsureSuccessStatusCode();
        return Describe(first, first.Content.Headers.ContentRange?.Length ?? first.Content.Headers.ContentLength);
    }

    /// <summary>Downloads a source into its place and writes its note. Retries a broken connection, resuming each time.</summary>
    /// <param name="source">What to download.</param>
    /// <param name="store">Where it goes.</param>
    /// <param name="onBytes">Told how many bytes of the file are here so far.</param>
    /// <param name="cancellation">Stops it; what arrived stays, for the next Download to resume.</param>
    public async Task Fetch(Source source, SourceStore store, Action<long> onBytes, CancellationToken cancellation)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(store.PathOf(source))!);
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                await FetchOnce(source, store, onBytes, cancellation).ConfigureAwait(false);
                return;
            }
            catch (Exception e) when (attempt < Attempts && e is HttpRequestException or IOException or TimeoutException && !cancellation.IsCancellationRequested)
            {
                await Task.Delay(_pause * (1 << (attempt - 1)), cancellation).ConfigureAwait(false);
            }
        }
    }

    private static async Task FetchOnce(Source source, SourceStore store, Action<long> onBytes, CancellationToken cancellation)
    {
        var part = store.PartOf(source);
        var partTag = store.PartTagOf(source);
        var tag = File.Exists(partTag) ? await File.ReadAllTextAsync(partTag, cancellation).ConfigureAwait(false) : null;
        long kept = tag is not null ? store.PartSize(source) : 0;

        using var request = new HttpRequestMessage(HttpMethod.Get, source.Url);
        if (kept > 0)
        {
            request.Headers.Range = new RangeHeaderValue(kept, null);
            request.Headers.IfRange = new RangeConditionHeaderValue(EntityTagHeaderValue.Parse(tag!));
        }
        using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation).ConfigureAwait(false);
        if (IsGone(response.StatusCode)) throw Gone(source, response.StatusCode);
        if (response.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable)
        {
            // What was kept doesn't fit the file any more: the next attempt starts over.
            File.Delete(part);
            File.Delete(partTag);
            throw new IOException("the host refused to resume");
        }
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"the host answered {(int)response.StatusCode} {response.ReasonPhrase}", null, response.StatusCode);
        // A page where a data file should be: the address now leads somewhere else.
        if (response.Content.Headers.ContentType?.MediaType == "text/html")
            throw new SourceGoneException($"{source.Name}: {source.Url} now answers with a web page, not the file. The source has moved; see docs/DATA.md, \"Sources can disappear\".");

        bool resuming = response.StatusCode == HttpStatusCode.PartialContent;
        long start = resuming ? kept : 0; // a whole answer to a resume means the file changed: start over
        long? total = resuming ? response.Content.Headers.ContentRange?.Length : response.Content.Headers.ContentLength;
        var remote = Describe(response, total);

        if (!resuming)
        {
            if (remote.ETag is { } now)
                await File.WriteAllTextAsync(partTag, now, cancellation).ConfigureAwait(false);
            else if (File.Exists(partTag))
                File.Delete(partTag);
        }

        await using (var file = new FileStream(part, resuming ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20, useAsync: true))
        await using (var body = await response.Content.ReadAsStreamAsync(cancellation).ConfigureAwait(false))
        {
            var buffer = new byte[1 << 20];
            long here = start;
            onBytes(here);
            while (true)
            {
                using var quiet = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
                quiet.CancelAfter(Silence);
                int read;
                try
                {
                    read = await body.ReadAsync(buffer, quiet.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
                {
                    throw new TimeoutException("the host went silent");
                }
                if (read == 0) break;
                await file.WriteAsync(buffer.AsMemory(0, read), cancellation).ConfigureAwait(false);
                here += read;
                onBytes(here);
            }
            if (total is { } expected && here != expected)
                throw new IOException($"the connection ended at {here:N0} of {expected:N0} bytes");
        }

        File.Move(part, store.PathOf(source), overwrite: true);
        if (File.Exists(partTag)) File.Delete(partTag);
        store.WriteNote(source, remote, new FileInfo(store.PathOf(source)).Length);
    }

    private static bool IsGone(HttpStatusCode status) => status is HttpStatusCode.NotFound or HttpStatusCode.Gone;

    private static SourceGoneException Gone(Source source, HttpStatusCode status)
        => new($"{source.Name}: {source.Url} answers {(int)status}. The host took it down or moved it; see docs/DATA.md, \"Sources can disappear\".");

    private static RemoteFile Describe(HttpResponseMessage response, long? size)
        => new(size, response.Headers.ETag?.ToString(), response.Content.Headers.LastModified);
}
