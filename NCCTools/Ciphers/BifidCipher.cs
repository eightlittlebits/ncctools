using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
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

        private int SuggestPeriod(string text)
        {
            var bestScore = double.MinValue;
            var bestPeriod = 0;

            for (int i = 2; i < 30; i++)
            {
                var coordinates = BifidCipher.RecoverCoordinates(Analysis.Normalize(text), i);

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

        public (string square, int period) GetRandomKey(Random random)
        {
            char[] alphabet = "ABCDEFGHIKLMNOPQRSTUVWXYZ".ToCharArray();

            for (int i = alphabet.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (alphabet[i], alphabet[j]) = (alphabet[j], alphabet[i]);
            }

            return (new string(alphabet), _suggestedPeriod);
        }

        public (string square, int period) MutateKey(Random random, (string square, int period) existingKey)
        {
            var (first, second) = GenerateRandomNumberPair(random, 25);

            var c = existingKey.square.ToCharArray();

            (c[first], c[second]) = (c[second], c[first]);

            return (new string(c), existingKey.period);
        }

        private static (int, int) GenerateRandomNumberPair(Random random, int maximum)
        {
            int first = random.Next(maximum);
            int second;

            do
            {
                second = random.Next(maximum);
            }
            while (second == first);

            return (first, second);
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
