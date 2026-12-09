using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NCCTools.Utilities;

namespace NCCTools.Ciphers
{
    internal class BlockTranspositionCipher : ICipher<string>
    {
        private static string TransposeBlocksWithKey(string text, int[] key)
        {
            var normalized = Analysis.Normalize(text);
            var result = new StringBuilder(normalized.Length);
            int keyLength = key.Length;

            for (int i = 0; i < normalized.Length; i += keyLength)
            {
                int blockLength = Math.Min(keyLength, normalized.Length - i);

                var block = normalized.Substring(i, blockLength);

                foreach (var c in key)
                    if (c < block.Length)
                        result.Append(block[c]);
            }

            return result.ToString();
        }

        public string Encrypt(string plainText, string key)
        {
            return TransposeBlocksWithKey(plainText, GenerateKeyFromString(key));
        }

        public string Decrypt(string cipherText, string key)
        {
            return TransposeBlocksWithKey(cipherText, InvertKey(GenerateKeyFromString(key)));
        }

        public (string key, string plainText) Solve(string cipherText)
        {
            NgramScoring ngramScoring = new();

            double bestScore = double.MinValue;
            string bestPlainText = string.Empty;
            int[] bestKey = [];

            List<(double score, int[] key, string plainText)> solveCandidates = [];

            foreach (var keyLength in Enumerable.Range(2, 7))
            {
                int[] startingKey = Enumerable.Range(0, keyLength).ToArray();
                foreach (var candidateKey in IterTools.Permutations(startingKey))
                {
                    var plainText = TransposeBlocksWithKey(cipherText, candidateKey);
                    var score = ngramScoring.ScoreText(plainText);

                    if(score > bestScore)
                    {
                        bestScore = score;
                        bestPlainText = plainText;
                        bestKey = (int[])candidateKey.Clone();
                    }
                }
            }

            return (GenerateStringFromKey(bestKey), bestPlainText);
        }

        public static int[] GenerateKeyFromString(string key)
        {
            char[] sorted = key.ToCharArray();
            Array.Sort(sorted);

            int[] order = new int[key.Length];

            for (int i = 0; i < key.Length; i++)
            {
                order[i] = Array.IndexOf(sorted, key[i]);
            }

            return order;
        }

        public static string GenerateStringFromKey(int[] key)
        {
            char[] surrogateKey = new char[key.Length];

            for (int i = 0; i < key.Length; i++)
            {
                surrogateKey[i] = (char)('A' + key[i]);
            }

            return new string(surrogateKey);
        }

        public static int[] InvertKey(int[] key)
        {
            int[] inverseKey = Enumerable.Range(0, key.Length).ToArray();

            Array.Sort(key, inverseKey);

            return inverseKey;
        }
    }
}
