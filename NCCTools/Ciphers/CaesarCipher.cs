using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics.Metrics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NCCTools.Utilities;

namespace NCCTools.Ciphers
{
    internal class CaesarCipher : ICipher<int>
    {
        public string Encrypt(string plainText, int key)
        {
            var cipherText = new StringBuilder(plainText.Length);

            foreach (char c in plainText)
            {
                if (!char.IsAsciiLetter(c))
                    cipherText.Append(c);
                else
                {
                    cipherText.Append(ShiftLetter(c, key));
                }

            }

            return cipherText.ToString();
        }

        public static char ShiftLetter(char c, int shift)
        {
            var offset = char.IsUpper(c) ? 'A' : 'a';

            var n = c - offset;

            //n = IntExtensions.Mod(n + shift, 26);
            n = (n + shift).Mod(26);

            return (char)(n + offset);
        }

        public string Decrypt(string cipherText, int key)
        {
            return Encrypt(cipherText, key * -1);
        }

        public (int key, string plainText) Solve(string cipherText)
        {
            var lowestScore = double.MaxValue;
            var bestKey = 0;
            var bestPlainText = string.Empty;

            for (int i = 0; i < 26; i++)
            {
                string plainText = Decrypt(cipherText, i);
                double score = Analysis.ChiSquaredScore(plainText);

                //Console.WriteLine($"Key: {i} Score: {score} Plain: {plainText}");

                if (score < lowestScore)
                {
                    lowestScore = score;
                    bestPlainText = plainText;
                    bestKey = i;
                }
            }

            return (bestKey, bestPlainText);
        }
    }
}
