using System.Numerics;

public class Solver
{
   public static void Main()
   {
      bool useSample = false;
      List<string> input = ParseInput(useSample ? "sample.txt" : "input.txt");

      // Parse buttons
      Button[] buttons =
      [
         .. input[0]
            .Split(' ')
            .Select(buttonString =>
            {
               buttonString = buttonString.Trim('[', ']');
               if (buttonString.Length == 1)
                  return new Button(Button.Operator.Append, int.Parse(buttonString));

               return buttonString[0] switch
               {
                  '*' => new Button(Button.Operator.Multiply, int.Parse("" + buttonString[1])),
                  '/' => new Button(Button.Operator.Divide, int.Parse("" + buttonString[1])),
                  'o' => new Button(Button.Operator.Oct),
                  'b' => new Button(Button.Operator.Backspace),
                  _ => new Button(
                     Button.Operator.Shift,
                     int.Parse("" + buttonString[0]),
                     int.Parse("" + buttonString[3])
                  ),
               };
            }),
      ];

      // Get sequences we can press the buttons in
      Button[][] buttonCombos = [.. GetPressSequences(buttons, 3)];
      // Press them and sum the distinct results
      Console.WriteLine(
         $"A: {buttonCombos.Select(combo => combo.Aggregate("0", (input, button) => button.ApplyOperator(input))).Distinct().Sum(int.Parse)}"
      );
      // Find all the display values we can possibly make.
      Console.WriteLine($"B: {FindAllPossibleDisplayValues(buttons).Sum(int.Parse)}");
   }

   // Get all unique combinations of button presses
   static List<Button[]> GetPressSequences(Button[] buttons, int maxNumPresses)
   {
      List<Button[]> result = [];
      List<Button[]> sequences =
      [
         [],
      ];

      for (int length = 1; length <= maxNumPresses; length++)
      {
         sequences =
         [
            .. sequences.SelectMany(sequence =>
               buttons.Select(button => sequence.Append(button).ToArray())
            ),
         ];
         result.AddRange(sequences);
      }

      return result;
   }

   // Finds all possible values that can be displayed on the microwave
   static HashSet<string> FindAllPossibleDisplayValues(Button[] buttons)
   {
      HashSet<string> seenBefore = ["0"];
      Queue<string> toExplore = new(["0"]);

      while (toExplore.Count > 0)
      {
         string currentDisplayValue = toExplore.Dequeue();
         // Try all buttons for current display value
         foreach (var button in buttons)
         {
            string nextDisplayValue = button.ApplyOperator(currentDisplayValue);
            // If not already seen before, add it to the list of known numbers
            if (seenBefore.Add(nextDisplayValue))
               toExplore.Enqueue(nextDisplayValue);
         }
      }
      return seenBefore;
   }

   public class Button(Button.Operator op, int a = -1, int b = -1)
   {
      public BigInteger A { get; set; } = (BigInteger)a;
      public BigInteger B { get; set; } = (BigInteger)b;

      public Operator Op { get; set; } = op;

      public enum Operator
      {
         Append,
         Multiply,
         Divide,
         Shift,
         Oct,
         Backspace,
      }

      public string ApplyOperator(string input)
      {
         string result = Op switch
         {
            Operator.Append => input == "0" ? _ = A.ToString() : input + A.ToString(),
            Operator.Multiply => (BigInteger.Parse(input) * A).ToString(),
            Operator.Divide => (BigInteger.Parse(input) / A).ToString(),
            Operator.Shift => input.Replace(A.ToString(), B.ToString()),
            Operator.Oct => Convert.ToString((int)BigInteger.Parse(input), 8),
            Operator.Backspace => input.Length > 1 ? new string([.. input.SkipLast(1)]) : "0",
            _ => throw new NotImplementedException("Operator not implemented"),
         };

         // Do nothing if this resulted into a number that is too big for the display
         if (result.Length > 4)
            return input;
         return result;
      }
   }

   static List<string> ParseInput(string path) =>
      [.. File.ReadLines(path).TakeWhile(line => !string.IsNullOrWhiteSpace(line))];
}
