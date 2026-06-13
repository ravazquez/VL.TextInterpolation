using VL.TextInterpolation;

Console.WriteLine("=== NonLetterBehavior Comparison ===\n");
Console.WriteLine("Transitioning 'A1' -> 'Z9'\n");

var snap = new AlphabeticSpace(NonLetterBehavior: NonLetterBehavior.Snap);
var fade = new AlphabeticSpace(NonLetterBehavior: NonLetterBehavior.Fade);
var hold = new AlphabeticSpace(NonLetterBehavior: NonLetterBehavior.Hold);

Console.WriteLine("Progress | Snap      | Fade      | Hold");
Console.WriteLine("---------|-----------|-----------|----------");

for (float p = 0f; p <= 1.01f; p += 0.1f)
{
    var pClamped = Math.Min(p, 1f);
    var snapResult = TextLerp.Lerp("A1", "Z9", pClamped, snap);
    var fadeResult = TextLerp.Lerp("A1", "Z9", pClamped, fade);
    var holdResult = TextLerp.Lerp("A1", "Z9", pClamped, hold);
    
    Console.WriteLine($"  {pClamped:F1}     | {snapResult.Text,-9} | {fadeResult.Text,-9} | {holdResult.Text}");
}

Console.WriteLine("\n--- Comparing States at p=0.3 and p=0.7 ---\n");

foreach (var p in new[] { 0.3f, 0.7f })
{
    Console.WriteLine($"At p={p}:");
    
    var fadeResult = TextLerp.Lerp("A1", "Z9", p, fade);
    var snapResult = TextLerp.Lerp("A1", "Z9", p, snap);
    
    var fadeNonLetter = fadeResult.Characters.Skip(1).First();
    var snapNonLetter = snapResult.Characters.Skip(1).First();
    
    Console.WriteLine($"  Fade: '{fadeNonLetter.Character}' State={fadeNonLetter.State}");
    Console.WriteLine($"  Snap: '{snapNonLetter.Character}' State={snapNonLetter.State}");
    Console.WriteLine();
}
