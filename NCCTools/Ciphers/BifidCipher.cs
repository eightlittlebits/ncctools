using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NCCTools.Utilities;
using static System.Net.Mime.MediaTypeNames;

namespace NCCTools.Ciphers
{
    internal class BifidCipher : IClimbableCipher<(string square, int period)>
    {
        private int _suggestedPeriod;

        public string Decrypt(string cipherText, (string square, int period) key)
        {
            cipherText = Analysis.Normalize(cipherText);

            Span<int> lookup = stackalloc int[26];

            for (int i = 0; i < key.square.Length; i++)
            {
                lookup[key.square[i] - 'A'] = i;
            }

            char[] plaintext = new char[cipherText.Length];

            for (int start = 0; start < cipherText.Length; start += key.period)
            {
                int blockLength =
                    Math.Min(key.period, cipherText.Length - start);

                int[] digits = new int[blockLength * 2];

                for (int i = 0; i < blockLength; i++)
                {
                    int pos =
                        lookup[cipherText[start + i] - 'A'];

                    digits[2 * i] = pos / 5;
                    digits[2 * i + 1] = pos % 5;
                }

                for (int i = 0; i < blockLength; i++)
                {
                    int row = digits[i];
                    int col = digits[i + blockLength];

                    plaintext[start + i] = key.square[row * 5 + col];
                }
            }

            return new string(plaintext);
        }

        public static int[] RecoverCoordinates(ReadOnlySpan<char> ciphertext, int period)
        {
            string square = "ABCDEFGHIKLMNOPQRSTUVWXYZ";// "CIPHERABDFGKLMNOQSTUVWXYZ";
            var coords = new List<int>();

            for (int blockStart = 0; blockStart < ciphertext.Length; blockStart += period)
            {
                int blockLength = Math.Min(period, ciphertext.Length - blockStart);

                int[] digits = new int[blockLength * 2];

                // Convert ciphertext letters to digit stream
                for (int i = 0; i < blockLength; i++)
                {
                    int pos = square.IndexOf(ciphertext[blockStart + i]);

                    digits[2 * i] = pos / 5 + 1;
                    digits[2 * i + 1] = pos % 5 + 1;
                }

                // Undo Bifid interleaving
                for (int i = 0; i < blockLength; i++)
                {
                    int row = digits[i];
                    int col = digits[i + blockLength];

                    coords.Add(row * 10 + col);
                }
            }

            return coords.ToArray();
        }

        public static double CoordinateIoC(ReadOnlySpan<int> coords)
        {
            Span<int> counts = stackalloc int[25];

            foreach (int coord in coords)
            {
                var row = coord / 10;
                var col = coord % 10;
                var index = (row - 1) * 5 + (col - 1);

                counts[index]++;
            }

            long numerator = 0;

            foreach (int count in counts)
            {
                numerator += (long)count * (count - 1);
            }

            int N = coords.Length;

            return N < 2
                ? 0
                : (double)numerator / (N * (N - 1));
        }

        public string Encrypt(string plainText, (string square, int period) key)
        {
            throw new NotImplementedException();
        }

        public (string square, int period) GetInitialKey(string text)
        {
            return GetRandomKey(new Random());
        }

        public static int SuggestPeriod(string text, int maximumPeriod = 30)
        {
            var bestScore = double.MinValue;
            var bestPeriod = 0;

            for (int i = 2; i < maximumPeriod; i++)
            {
                var coordinates = RecoverCoordinates(Analysis.Normalize(text), i);

                double score = CoordinateIoC(coordinates);

                //Console.WriteLine($"Key: {i} Score: {score} Plain: {plainText}");

                if (score > bestScore)
                {
                    bestScore = score;
                    bestPeriod = i;
                }
            }

            return bestPeriod;
        }

        public static int EstimateKeyLengthWithIoC(string cipherText, int maximumKeyLength)
        {
            var normalized = Analysis.Normalize(cipherText);

            var keyIocs = new List<(int keyLength, double ioc)>();

            for (int i = 2; i < maximumKeyLength; i++)
            {
                var groups = SplitStringByNthCharacter(normalized, i);

                var averageIoC = groups.Average(Analysis.IndexOfCoincidence);

                keyIocs.Add((i, averageIoC));
            }

            foreach (var group in keyIocs)
            {
                Console.WriteLine($"Key Length: {group.keyLength:00} IoC: {group.ioc}");
            }

            return keyIocs.OrderByDescending(x => x.ioc).First().keyLength;
        }

        private static IEnumerable<string> SplitStringByNthCharacter(string text, int splitCount)
        {
            var normalized = Analysis.Normalize(text);

            List<char>[] groups = new List<char>[splitCount];

            for (int i = 0; i < splitCount; i++)
            {
                groups[i] = [];
            }

            // split the cipher into keylength strings
            for (int i = 0; i < normalized.Length; i++)
            {
                groups[i % splitCount].Add(normalized[i]);
            }

            return groups.Select(x => new string(x.ToArray()));
        }

        public (string square, int period) GetRandomKey(Random random)
        {
            char[] key = "ABCDEFGHIKLMNOPQRSTUVWXYZ".ToCharArray();

            random.Shuffle(key);

            return (new string(key), _suggestedPeriod);
        }

        public (string square, int period) MutateKey(Random random, (string square, int period) existingKey)
        {
            var (first, second) = NumberUtils.GenerateRandomNumberPair(random, 25);

            var c = existingKey.square.ToCharArray();

            (c[first], c[second]) = (c[second], c[first]);

            return (new string(c), existingKey.period);
        }

        public ((string square, int period) key, string plainText) Solve(string cipherText)
        {
            var scorer = new NgramScoring();

            var hillClimber = new HillClimber<(string square, int period)>(this, scorer);

            _suggestedPeriod = SuggestPeriod(cipherText);

            var key = hillClimber.SearchForKey(cipherText);

            return (key, Decrypt(cipherText, key));
        }


    }
}
