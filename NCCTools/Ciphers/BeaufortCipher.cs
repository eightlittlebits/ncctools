using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using NCCTools.Utilities;

namespace NCCTools.Ciphers
{
    internal class BeaufortCipher : ICipher<string>
    {
        public string Decrypt(string cipherText, string key)
        {
            return Encrypt(cipherText, key);
        }

        public string Encrypt(string plainText, string key)
        {
            var cipherText = new StringBuilder(plainText.Length);

            int keyLength = key.Length;
            int[] keyOffset = key.ToUpper().ToCharArray().Select(c => (c - 'A')).ToArray();
            int keyIndex = 0;

            foreach (char c in plainText)
            {
                if (!char.IsAsciiLetter(c))
                    cipherText.Append(c);
                else
                {
                    var k = keyOffset[keyIndex++ % keyLength];

                    cipherText.Append((char)((k - (c - 'A')).Mod(26) + 'A'));
                }
            }

            return cipherText.ToString();
        }

        public (string key, string plainText) Solve(string cipherText)
        {
            int estimatedKeyLength = EstimateKeyLengthWithIoC(cipherText, 10);

            string suggestedKey = SuggestKey(cipherText, estimatedKeyLength);

            return (suggestedKey, Decrypt(cipherText, suggestedKey));
        }

        private static int EstimateKeyLengthWithIoC(string cipherText, int maximumKeyLength)
        {
            var normalized = Analysis.Normalize(cipherText);

            var keyIocs = new List<(int keyLength, double ioc)>();

            for (int i = 2; i < maximumKeyLength; i++)
            {
                var groups = SplitStringByNthCharacter(normalized, i);

                var averageIoC = groups.Average(Analysis.IndexOfCoincidence);

                keyIocs.Add((i, averageIoC));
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

        private static string SuggestKey(string text, int keyLength)
        {
            var normalized = Analysis.Normalize(text);

            var groups = SplitStringByNthCharacter(normalized, keyLength);

            return new string(groups.Select(group => (char)('A' + SolveBeaufort(group).key)).ToArray());
        }

        public static (int key, string plainText) SolveBeaufort(string cipherText)
        {
            var lowestScore = double.MaxValue;
            var bestKey = 0;
            var bestPlainText = string.Empty;

            for (int i = 0; i < 26; i++)
            {
                StringBuilder plainText = new StringBuilder();

                foreach (char c in cipherText)
                {
                    if (!char.IsAsciiLetter(c))
                        plainText.Append(c);
                    else
                    {
                        plainText.Append((char)((i - (c - 'A')).Mod(26) + 'A'));
                    }
                }

                double score = Analysis.ChiSquaredScore(plainText.ToString());

                //Console.WriteLine($"Key: {i} Score: {score} Plain: {plainText}");

                if (score < lowestScore)
                {
                    lowestScore = score;
                    bestPlainText = plainText.ToString();
                    bestKey = i;
                }
            }

            return (bestKey, bestPlainText);
        }
    }
}
