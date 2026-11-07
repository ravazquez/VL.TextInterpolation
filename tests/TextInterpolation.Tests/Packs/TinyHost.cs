using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace VL.TextInterpolation.Tests.Packs;

/// <summary>
/// A small web host on this machine, standing in for the sources' hosts: it answers HEAD and GET,
/// resumes by Range and If-Range as they do, and can misbehave the ways real hosts do: break a
/// connection, change a file, take one down, answer with a web page, or hold a download open.
/// </summary>
internal sealed class TinyHost : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _closing = new();

    public TinyHost()
    {
        _listener.Start();
        _ = Task.Run(AcceptLoop);
    }

    /// <summary>The address of the host; a file is at this plus "/" plus its name.</summary>
    public string Address => $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}";

    public ConcurrentDictionary<string, (byte[] Content, string ETag)> Files { get; } = new();

    /// <summary>How many downloads each file has seen, resumed ones included.</summary>
    public ConcurrentDictionary<string, int> Downloads { get; } = new();

    /// <summary>The Range headers asked for, per file.</summary>
    public ConcurrentDictionary<string, ConcurrentBag<long>> Resumes { get; } = new();

    /// <summary>A file's next download breaks after this many bytes (once).</summary>
    public ConcurrentDictionary<string, long> BreakAfter { get; } = new();

    /// <summary>Files this host doesn't have.</summary>
    public ConcurrentDictionary<string, bool> TakenDown { get; } = new();

    /// <summary>Files that answer with a web page, as a moved address might.</summary>
    public ConcurrentDictionary<string, bool> WebPages { get; } = new();

    /// <summary>A file whose download stops after half its bytes, until <see cref="Release"/>.</summary>
    public string? HeldFile { get; set; }

    /// <summary>Set once the held file's download has sent what it will.</summary>
    public ManualResetEventSlim Holding { get; } = new(false);

    /// <summary>Lets the held download go on.</summary>
    public ManualResetEventSlim Release { get; } = new(false);

    public void Put(string name, byte[] content, string tag = "v1") => Files[name] = (content, $"\"{tag}\"");

    public void Dispose()
    {
        _closing.Cancel();
        Release.Set();
        _listener.Stop();
    }

    private async Task AcceptLoop()
    {
        try
        {
            while (!_closing.IsCancellationRequested)
            {
                var client = await _listener.AcceptTcpClientAsync(_closing.Token);
                _ = Task.Run(() => Answer(client));
            }
        }
        catch (Exception e) when (e is OperationCanceledException or SocketException or ObjectDisposedException)
        {
            // The test is over.
        }
    }

    private void Answer(TcpClient client)
    {
        using (client)
            try
            {
                var stream = client.GetStream();
                var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
                var request = reader.ReadLine()?.Split(' ');
                if (request is not { Length: 3 }) return;
                var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (var line = reader.ReadLine(); !string.IsNullOrEmpty(line); line = reader.ReadLine())
                {
                    var colon = line.IndexOf(':');
                    if (colon > 0) headers[line[..colon]] = line[(colon + 1)..].Trim();
                }
                Respond(stream, request[0], Uri.UnescapeDataString(request[1].TrimStart('/')), headers);
            }
            catch (Exception e) when (e is IOException or SocketException or ObjectDisposedException)
            {
                // The other end went away: an aborted download.
            }
    }

    private void Respond(Stream stream, string method, string name, Dictionary<string, string> headers)
    {
        void Head(string status, long length, string contentType, string? tag = null, string? extra = null)
        {
            var text = new StringBuilder($"HTTP/1.1 {status}\r\nContent-Length: {length}\r\nContent-Type: {contentType}\r\nAccept-Ranges: bytes\r\nConnection: close\r\n");
            if (tag is not null) text.Append($"ETag: {tag}\r\n");
            if (extra is not null) text.Append(extra).Append("\r\n");
            text.Append("\r\n");
            stream.Write(Encoding.ASCII.GetBytes(text.ToString()));
        }

        if (WebPages.ContainsKey(name))
        {
            var page = Encoding.ASCII.GetBytes("<html>We moved!</html>");
            Head("200 OK", page.Length, "text/html");
            if (method == "GET") stream.Write(page);
            return;
        }
        if (TakenDown.ContainsKey(name) || !Files.TryGetValue(name, out var file))
        {
            Head("404 Not Found", 0, "text/plain");
            return;
        }
        if (method == "HEAD")
        {
            Head("200 OK", file.Content.Length, "application/octet-stream", file.ETag);
            return;
        }

        Downloads.AddOrUpdate(name, 1, (_, n) => n + 1);
        long start = 0;
        var resumes = headers.TryGetValue("Range", out var range) && range.StartsWith("bytes=", StringComparison.Ordinal)
            && (!headers.TryGetValue("If-Range", out var ifRange) || ifRange == file.ETag);
        if (resumes)
        {
            start = long.Parse(range!["bytes=".Length..].Split('-')[0]);
            Resumes.GetOrAdd(name, _ => new ConcurrentBag<long>()).Add(start);
            Head("206 Partial Content", file.Content.Length - start, "application/octet-stream", file.ETag,
                $"Content-Range: bytes {start}-{file.Content.Length - 1}/{file.Content.Length}");
        }
        else
        {
            Head("200 OK", file.Content.Length, "application/octet-stream", file.ETag);
        }

        var end = (long)file.Content.Length;
        if (BreakAfter.TryRemove(name, out var limit)) end = Math.Min(end, start + limit);
        if (HeldFile == name && !resumes)
        {
            var half = file.Content.Length / 2;
            stream.Write(file.Content, 0, half);
            stream.Flush();
            Holding.Set();
            Release.Wait(_closing.Token);
            stream.Write(file.Content, half, file.Content.Length - half);
            return;
        }
        stream.Write(file.Content, (int)start, (int)(end - start));
    }
}
