using System.Numerics;

public class Solver
{
   public static void Main()
   {
      List<string> input = Parse_Input("input.txt");

      // 'true' is a tree, 'false' is ground
      bool[][] grid = [.. input.Select(line => (bool[])[.. line.Select(c => c == '#')])];

      Console.WriteLine($"A: {CountSquares(grid)}");
      Console.WriteLine($"B: {CountSquaresRotated(grid)}");
   }

   private static int CountSquares(bool[][] grid) =>
      (
         from y in Enumerable.Range(0, grid.Length)
         from x in Enumerable.Range(0, grid[0].Length)
         select CountStraightSquares(new Vector2i(x, y), grid)
      ).Sum();

   // Simple squares
   private static int CountStraightSquares(Vector2i topLeft, bool[][] grid)
   {
      int h = grid.Length;
      int w = grid[0].Length;

      int delta = 1;
      int count = 0;

      // Start with a 1x1 square and grow it by one cell on every pass
      // until the right or bottom edge leaves the grid.
      var topRight = topLeft + new Vector2i(delta, 0);
      var bottomLeft = topLeft + new Vector2i(0, delta);
      var bottomRight = topLeft + new Vector2i(delta, delta);

      // Returns true if a given point is a tree; false if it is out of bounds or not a tree
      bool IsTree(Vector2i coord) =>
         coord.X >= 0 && coord.Y >= 0 && coord.X < w && coord.Y < h && grid[coord.Y][coord.X];

      while (topRight.X < w && bottomRight.Y < h)
      {
         if (IsTree(topLeft) && IsTree(topRight) && IsTree(bottomLeft) && IsTree(bottomRight))
            count += 1;

         // Grow the square by one cell on every side.
         topRight += new Vector2i(delta, 0);
         bottomLeft += new Vector2i(0, delta);
         bottomRight += new Vector2i(delta, delta);
      }

      return count;
   }

   private static int CountSquaresRotated(bool[][] grid)
   {
      int h = grid.Length;
      int w = grid[0].Length;

      // Returns true if a given point is a tree; false if it is out of bounds or not a tree
      bool IsTree(Vector2i coord) =>
         coord.X >= 0 && coord.Y >= 0 && coord.X < w && coord.Y < h && grid[coord.Y][coord.X];

      // Select all trees in the grid; the starting corner must always be a tree
      var trees =
         from y in Enumerable.Range(0, h)
         from x in Enumerable.Range(0, w)
         let coord = new Vector2i(x, y)
         where IsTree(coord)
         select coord;

      int count = 0;
      foreach (Vector2i firstCorner in trees)
      {
         // Find all possible squares with this corner
         // The first side of the square is defined by a vector (a, b) where a > 0 and b >= 0
         for (int a = 1; a < w; a++) // limit a to the width of the grid
         {
            for (int b = 0; b < h; b++) // limit b to the height of the grid
            {
               Vector2i side = new(a, b);
               Vector2i turnedSide = side.Rotate90();

               // Walk around the square to find the other three corners
               Vector2i secondCorner = firstCorner + side;
               Vector2i thirdCorner = secondCorner + turnedSide;
               Vector2i fourthCorner = firstCorner + turnedSide;

               // If all corners are in bounds and trees, we have found a square
               if (IsTree(secondCorner) && IsTree(thirdCorner) && IsTree(fourthCorner))
                  count++;
            }
         }
      }
      return count;
   }

   public readonly struct Vector2i(int x, int y) : IAdditionOperators<Vector2i, Vector2i, Vector2i>
   {
      public readonly int X = x;
      public readonly int Y = y;

      public static Vector2i operator +(Vector2i left, Vector2i right) =>
         new(left.X + right.X, left.Y + right.Y);

      public Vector2i Rotate90() => new(-Y, X);
   }

   static List<string> Parse_Input(string path) =>
      [.. File.ReadLines(path).TakeWhile(line => !string.IsNullOrWhiteSpace(line))];
}
