public class Solver
{
   public static void Main()
   {
      bool useSample = false;
      List<string> input = Parse_Input(useSample ? "sample.txt" : "input.txt");

      Console.WriteLine($"A: {input.Sum(MinInstructions)}");
      Console.WriteLine($"B: {MinInstructions(string.Concat(input))}");
   }

   // Start at an instruction set of length 1,
   // if it fits, return that length.
   // if it doens't, grow length by 1.
   // we know the instruction will fit at some point
   // because the instruction can be as long as the barcode itself.
   private static int MinInstructions(string barcode) =>
      Enumerable.Range(1, barcode.Length).First(length => Fits(barcode, length));

   // The instruction fits the barcode if each slot in the instruction only has to print one color
   private static bool Fits(string barcode, int instructionLength) =>
      // create one index per instruction slot
      Enumerable
         .Range(0, instructionLength)
         // stop at first conflicting slot, true only if every slot passes
         .All(slotIndex =>
            barcode
               // grab all colors that this slotIndex would print at
               .Where((color, barcodeIndex) => barcodeIndex % instructionLength == slotIndex)
               // as long as all ? are filled by one distinct color (which is what we're looking for), these don't matter
               .Where(color => color != '?')
               // eliminate duplicate colors (because the slot would print them anyway)
               .Distinct()
               // 0 colors: can be printed in any color; 1 color: slot must be this color; >=2 colors: conflicting colors
               .Count() <= 1
         );

   static List<string> Parse_Input(string path) =>
      [.. File.ReadLines(path).TakeWhile(line => !string.IsNullOrWhiteSpace(line))];
}
