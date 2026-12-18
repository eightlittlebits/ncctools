using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using NCCTools.Utilities;

namespace NCCTools.Ciphers
{
    internal class MonoAlphabeticSubstitutionCipher : IClimbableCipher<string>
    {
        public string Decrypt(string cipherText, string key)
        {
            key = BuildSubstitutionAlphabetFromKeyword(key);

            return Encrypt(cipherText, InvertSubstitutionAlphabet(key));
        }

        public string Encrypt(string plainText, string key)
        {
            key = BuildSubstitutionAlphabetFromKeyword(key);

            var upperKey = key.AsSpan();
            var lowerKey = key.ToLower().AsSpan();

            Span<char> result = stackalloc char[plainText.Length];

            for (int i = 0; i < plainText.Length; i++)
            {
                char letter = plainText[i];

                if (char.IsAsciiLetterUpper(letter))
                    result[i] = upperKey[letter - 'A'];
                else if (char.IsAsciiLetterLower(letter))
                    result[i] = lowerKey[letter - 'a'];
                else if (char.IsAsciiDigit(letter))
                    result[i] = lowerKey[letter - '0'];
                else
                    result[i] = letter;
            }

            return result.ToString();
        }

        public (string key, string plainText) Solve(string cipherText)
        {
            var scorer = new NgramScoring();

            var hillClimber = new HillClimber<string>(this, scorer);

            var key = hillClimber.SearchForKey(cipherText);

            return (key, Decrypt(cipherText, key));
        }

        public static string BuildSubstitutionAlphabetFromKeyword(string keyword)
        {
            const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ1234";

            HashSet<char> used = [];
            StringBuilder result = new();

            foreach (char c in keyword)
            {
                if (!char.IsAsciiLetterUpper(c) && !char.IsAsciiDigit(c))
                    continue;

                if (used.Add(c))
                    result.Append(c);
            }

            foreach (char c in alphabet)
            {
                if (used.Add(c))
                    result.Append(c);
            }

            return result.ToString();
        }

        public static string InvertSubstitutionAlphabet(string alphabet)
        {
            char[] inverse = "ABCDEFGHIJKLMNOPQRSTUVWXYZ1234".ToCharArray();

            Array.Sort(alphabet.ToCharArray(), inverse);

            return new string(inverse);
        }

        public string GetInitialKey(string text)
        {
            const string approximateEnglishFrequency =
            "ETAOINSHRDLCUMWFGYPBVKJXQZ";

            int[] counts = Analysis.LetterCount(text);

            int[] cipherLettersByFrequency = Enumerable
                .Range(0, 26)
                .OrderByDescending(index => counts[index])
                .ToArray();

            char[] key = new char[26];

            for (int i = 0; i < cipherLettersByFrequency.Length; i++)
            {
                int cipherLetterIndex = cipherLettersByFrequency[i];
                key[cipherLetterIndex] = approximateEnglishFrequency[i];
            }

            return new string(key);
        }

        public string GetRandomKey(Random random)
        {
            char[] key = "ABCDEFGHIJKLMNOPQRSTUVWXYZ1234".ToCharArray();

            random.Shuffle(key);

            return new string(key);
        }

        public string MutateKey(Random random, string existingKey)
        {
            var (first, second) = NumberUtils.GenerateRandomNumberPair(random, 26);

            var c = existingKey.ToCharArray();

            (c[first], c[second]) = (c[second], c[first]);

            return new string(c);
        }
    }
}
