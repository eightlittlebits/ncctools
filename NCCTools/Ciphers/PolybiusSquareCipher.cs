using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NCCTools.Utilities;

namespace NCCTools.Ciphers
{
    internal class PolybiusSquareCipher : ICipher<string>
    {
        public string Encrypt(string plainText, string key)
        {
            var cipherText = new StringBuilder(plainText.Length);

            char[] square = BuildPolybiusAlphabetFromKeyword(key).ToCharArray();

            plainText = plainText.ToUpper().Replace('J', 'I');

            foreach (char c in plainText)
            {
                if (!char.IsAsciiLetter(c))
                    cipherText.Append(c);
                else
                {
                    int index = square.IndexOf(c);

                    int col = index % 5 + 1;
                    int row = index / 5 + 1;

                    cipherText.Append($"{row}{col}");
                }
            }

            return cipherText.ToString();
        }

        public string Decrypt(string cipherText, string key)
        {
            char[] square = BuildPolybiusAlphabetFromKeyword(key).ToCharArray();

            var plainText = new StringBuilder(cipherText.Length);

            int i = 0;
            while (i < cipherText.Length)
            { 
                if (!char.IsAsciiDigit(cipherText[i]))
                {
                    plainText.Append(cipherText[i]);
                    i++;
                }
                else
                {
                    int row = cipherText[i] - '1';
                    int col = cipherText[i+1] - '1';

                    plainText.Append(square[row * 5 + col]);

                    i += 2;
                }
            }

            return plainText.ToString();
        }

        public (string key, string plainText) Solve(string cipherText)
        {
            //throw new NotImplementedException();

            // simple transposition with a plain alphabet
            var intermediateCipherText = Decrypt(cipherText, "");

            // solve as mono alphabetic substitution
            var (_, plainText) = new MonoAlphabeticSubstitutionCipher().Solve(intermediateCipherText);

            // recover polybius alphabet
            var alphabet = RecoverPolybiusAlphabet(cipherText, plainText);

            return (ExtractKeywordCandidate(alphabet), plainText);
        }

        public static string BuildPolybiusAlphabetFromKeyword(string keyword)
        {
            const string alphabet = "ABCDEFGHIKLMNOPQRSTUVWXYZ";

            keyword = keyword.ToUpper().Replace('J', 'I');

            HashSet<char> used = [];
            StringBuilder result = new();

            foreach (char c in keyword)
            {
                if (!char.IsAsciiLetterUpper(c))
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

        public static string RecoverPolybiusAlphabet(string cipherText, string plainText)
        {
            Dictionary<string, char> symbolToPlain = [];

            cipherText = Regex.Replace(cipherText, "[^0-9]", "");
            plainText = Analysis.Normalize(plainText);

            for (int i = 0; i < plainText.Length; i++)
            {
                string cipher = cipherText.Substring(i * 2, 2);
                char plain = plainText[i];

                symbolToPlain[cipher] = plain;
            }

            var result = new char[25];

            foreach (var kvp in symbolToPlain)
            {
                string coord = kvp.Key;

                int row = coord[0] - '1';
                int col = coord[1] - '1';

                result[row * 5 + col] = kvp.Value;
            }

            return new string(result);
        }

        public static string ExtractKeywordCandidate(string polybiusAlphabet)
        {
            const string alphabet = "ABCDEFGHIKLMNOPQRSTUVWXYZ";

            polybiusAlphabet = polybiusAlphabet.ToUpper();

            for (int keyLength = 1; keyLength <= polybiusAlphabet.Length; keyLength++)
            {
                string candidateKey = polybiusAlphabet.Substring(0, keyLength);

                HashSet<char> used = new(candidateKey);

                StringBuilder remainderExpected = new();

                foreach (char c in alphabet)
                {
                    if (!used.Contains(c))
                    {
                        remainderExpected.Append(c);
                    }
                }

                string actualRemainder = polybiusAlphabet.Substring(keyLength);

                if (remainderExpected.ToString().StartsWith(actualRemainder))
                {
                    return candidateKey;
                }
            }

            return polybiusAlphabet;
        }
    }
}
