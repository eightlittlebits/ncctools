using System.Text;
using NCCTools.Utilities;

namespace NCCTools.Ciphers
{
    internal class AffineCipher : ICipher<(int a, int b)>
    {
        public string Encrypt(string plainText, (int a, int b) key)
        {
            var cipherText = new StringBuilder(plainText.Length);

            foreach (char c in plainText)
            {
                if (!char.IsAsciiLetter(c))
                    cipherText.Append(c);
                else
                {
                    var offset = char.IsUpper(c) ? 'A' : 'a';

                    var n = c - offset;

                    //n = Analysis.Mod(n * key.a + key.b, 26);
                    n = (n * key.a + key.b).Mod(26);

                    cipherText.Append((char)(n + offset));
                }
            }

            return cipherText.ToString();
        }

        public string Decrypt(string cipherText, (int a, int b) key)
        {
            var plainText = new StringBuilder(cipherText.Length);

            key.a = ModularInverse(key.a);

            foreach (char c in cipherText)
            {
                if (!char.IsAsciiLetter(c))
                    plainText.Append(c);
                else
                {
                    var offset = char.IsUpper(c) ? 'A' : 'a';

                    var n = c - offset;

                    //n = IntExtensions.Mod(key.a * (n - key.b), 26);
                    n = (key.a * (n - key.b)).Mod(26);

                    plainText.Append((char)(n + offset));
                }

            }

            return plainText.ToString();
        }

        private static int ModularInverse(int a)
        {
            for (int i = 1; i < 26; i++)
            {
                if (a * i % 26 == 1)
                    return i;
            }

            throw new Exception("No inverse");
        }

        public ((int a, int b) key, string plainText) Solve(string cipherText)
        {
            int[] validAValues = { 1, 3, 5, 7, 9, 11, 15, 17, 19, 21, 23, 25, };

            var lowestScore = double.MaxValue;
            var bestA = 0;
            var bestB = 0;
            var bestPlainText = string.Empty;

            foreach (var a in validAValues)
            {
                for (int b = 0; b < 26; b++)
                {
                    string plainText = Decrypt(cipherText, (a, b));
                    double score = Analysis.ChiSquaredScore(plainText);

                    //Console.WriteLine($"A: {a} B: {b} Score: {score} Plain: {plainText}");

                    if (score < lowestScore)
                    {
                        lowestScore = score;
                        bestPlainText = plainText;
                        bestA = a;
                        bestB = b;
                    }
                }
            }

            return ((bestA, bestB), bestPlainText);
        }
    }
}
