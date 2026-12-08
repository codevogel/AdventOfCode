using System.Text;

public class Solver
{
   enum Type
   {
      AT,
      FROM,
      BETWEEN,
   }

   public static void Main()
   {
      bool useSample = false;
      List<string> input = ParseInput(useSample ? "sample.txt" : "input.txt");
      var split = input.SelectMany(line => line.Split(":")).ToArray();
      (string seed, int start, int length) = (
         split[1].Trim(" ").ToString(),
         int.Parse(split[3]),
         int.Parse(split[5])
      );

      var passwordIndices = seed.Select((s, i) => i);
      var hash = HashA(seed, passwordIndices, start + length, 1, seed);
      Console.WriteLine($"A: {hash.Substring(start - 1, length)}");

      const long offset = 100000000000000;
      var passwordB = FindPasswordB(seed, start + offset, length);
      Console.WriteLine($"B: {passwordB}");
   }

   private static string HashA(
      string hash,
      IEnumerable<int> indices,
      int stopLength,
      int n,
      string originalSeed
   )
   {
      // hash is long enough to find password, so return the hash
      if (indices.Count() > stopLength)
         return hash;

      // the next step of the hash will copy n indices starting from n - 1, in reverse order
      IEnumerable<int> copiedIndices = Enumerable.Range(n - 1, n).Reverse();

      // indices holds, for every letter in the hash,
      // the index it was copied from
      // add this step's copied indices to the end of it,
      // then rebuild the hash from it.
      var nextIndices = indices.Concat(copiedIndices);
      var nextHash = string.Join("", nextIndices.Select(i => hash[i]));

      // keep going until the hash is long enough to find the password
      return HashA(nextHash, nextIndices, stopLength, n + 1, originalSeed);
   }

   private static string FindPasswordB(string seed, long start, long length)
   {
      // collects the password letters as we find them
      StringBuilder sb = new();

      // find each letter of the password
      for (long passwordPos = start; passwordPos < start + length; passwordPos++)
      {
         // start at the position of the hash we want
         var hashPos = passwordPos;

         // the hash starts with the seed. every letter after the seed
         // is a copy of an earlier letter in the hash, which may itself be a copy.
         // so we keep jumping back to where the letter was copied from,
         // until we land inside the seed part of the hash.
         while (hashPos > seed.Length)
         {
            // currently, the hashPos is somewhere past the seed.
            // we need to figure out which step of the hash wrote it.

            // we start at step 1
            long n = 1;

            // in each step, we will copy n letters from the hash, and append them to the hash.
            // blockStartPos is where step n's block starts. step 1's block starts right after the seed.
            long blockStartPos = seed.Length + 1;

            // as long as the block at step (n + 1) starts at or before hashPos,
            // hashPos isn't in step n's block, so move on to the next step.
            //
            // each hash step adds n letters, so the next block starts n letters after the current block.
            while (blockStartPos + n <= hashPos)
               blockStartPos += n++;

            // n is now the step that wrote the letter at hashPos,
            // and hashPos is somewhere in step n's block, which starts at blockStartPos.

            // step n copied the n letters at positions n .. 2 * n - 1, inclusive,
            // and appended them to the hash as step n's block.
            // so the last position of the copied range is 2 * n - 1.
            var copiedRangeEndPos = 2 * n - 1;

            // now we need to shift the hashPos back to the position of the letter that was copied during step n
            // the letters copied during step n were appended in reverse order,
            // so we take the start position of the block,
            // add the position of the end of the copied range,
            // then subtract the hashPos to get the position of the letter that was copied.
            hashPos = blockStartPos + copiedRangeEndPos - hashPos;
         }

         // now hashPos is in the seed part of the hash, so we can just look up the letter in the seed.
         // positions are 1-indexed, so subtract 1
         sb.Append(seed[(int)hashPos - 1]);
      }

      return sb.ToString();
   }

   static List<string> ParseInput(string path) =>
      [.. File.ReadLines(path).TakeWhile(line => !string.IsNullOrWhiteSpace(line))];
}
