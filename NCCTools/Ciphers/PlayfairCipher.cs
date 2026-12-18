using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using NCCTools.Utilities;
using static System.Net.Mime.MediaTypeNames;

namespace NCCTools.Ciphers
{
    internal class PlayfairCipher : IClimbableCipher<string>
    {
        public string Decrypt(string cipherText, string key)
        {
            cipherText = Analysis.Normalize(cipherText);

            return ApplyPlayfairCipher(cipherText.AsSpan(), key.AsSpan(), -1);
        }

        public string Encrypt(string plainText, string key)
        {
            plainText = PrepareTextForEncryption(plainText);

            return ApplyPlayfairCipher(plainText.AsSpan(), key.AsSpan(), 1);
        }

        public static string PrepareTextForEncryption(string text)
        {
            // if we have two consecutive letters replace the second letter
            // with X, unless the first is X then replace with Z, eg:
            // HE LL O -> HE LX LO
            // DO XX IN G -> DO XZ XI NG

            var normalized = Analysis.Normalize(text).Replace('J', 'I').AsSpan();

            var result = new StringBuilder();

            for (int i = 0; i < normalized.Length; i += 2)
            {
                char first = normalized[i];
                char second = (i + 1 == normalized.Length) ? 'X' : normalized[i + 1];

                if (first == second)
                {
                    second = first != 'X' ? 'X' : 'Z';
                    i--;
                }

                result.Append(first);
                result.Append(second);
            }

            return result.ToString();
        }

        string ApplyPlayfairCipher(ReadOnlySpan<char> text, ReadOnlySpan<char> key, int coincidentOffset)
        {
            Span<char> result = stackalloc char[text.Length];

            for (int i = 0; i < text.Length; i += 2)
            {
                // get coordinates of the characters in the grid
                var first = GetKeyCoords(key, text[i]);
                var second = GetKeyCoords(key, text[i+1]);

                // same row?
                if (first.y == second.y)
                {
                    first.x = (first.x + coincidentOffset).Mod(5);
                    second.x = (second.x + coincidentOffset).Mod(5);
                }
                // same column?
                else if (first.x ==  second.x)
                {
                    first.y = (first.y + coincidentOffset).Mod(5);
                    second.y = (second.y + coincidentOffset).Mod(5);
                }
                // otherwise corners of the rectangle
                else
                {
                    // get opposite end of the rectangle on the same row
                    (first.x, second.x) = (second.x, first.x);
                }

                result[i] = key[first.y * 5 + first.x];
                result[i+1] = key[second.y * 5 + second.x];
            }

            return result.ToString();

            static (int x, int y) GetKeyCoords(ReadOnlySpan<char> key, char c)
            {
                int index = key.IndexOf(c);

                return (index % 5, index / 5);
            }
        }

        public string GetInitialKey(string text)
        {
            return GetRandomKey(new Random());
        }

        public string GetRandomKey(Random random)
        {
            char[] key = "ABCDEFGHIKLMNOPQRSTUVWXYZ".ToCharArray();

            random.Shuffle(key);

            return new string(key);
        }

        public string MutateKey(Random random, string existingKey)
        {
            //if (random.NextDouble() < 0.01)
            //{
            //    string key = existingKey;
            //    int swaps = random.Next(8, 12);
            //    for (int i = 0; i < swaps; i++)
            //    {
            //        key = GridMutations.SwitchLetters(random, key);
            //    }

            //    return key;
            //}

            //if (random.NextDouble() < 0.2)
            //    existingKey = GridMutations.SwitchLetters(random, existingKey);

            double mutationProbability = random.NextDouble();

            //Reverse entire grid(180°)  2 % 2 %
            if (mutationProbability < 0.02)
                return GridMutations.Reverse(existingKey);
            //Flip diagonally(transpose) 3 % 5 %
            else if (mutationProbability < 0.05)
                return GridMutations.FlipDiagonally(existingKey);
            //Flip horizontally   2 % 7 %
            else if (mutationProbability < 0.07)
                return GridMutations.FlipHorizontally(existingKey);
            //Flip vertically 2 % 9 %
            else if (mutationProbability < 0.09)
                return GridMutations.FlipVertically(existingKey);
            //Reverse a row   4 % 13 %
            else if (mutationProbability < 0.13)
                return GridMutations.ReverseRow(random, existingKey);
            //Reverse a column    4 % 17 %
            else if (mutationProbability < 0.17)
                return GridMutations.ReverseColumn(random, existingKey);
            //Roll a row    6 % 23 %
            else if (mutationProbability < 0.23)
                return GridMutations.RollRow(random, existingKey);
            //Roll a column 6 % 29 %
            else if (mutationProbability < 0.29)
                return GridMutations.RollColumn(random, existingKey);
            //Swap two rows   10 % 39 %
            else if (mutationProbability < 0.39)
                return GridMutations.SwitchRows(random, existingKey);
            //Swap two columns    10 % 49 %
            else
                return GridMutations.SwitchLetters(random, existingKey);
        }

        public (string key, string plainText) Solve(string cipherText)
        {
            var scorer = new NgramScoring();

            var hillClimber = new HillClimber<string>(this, scorer, restartCount: 100, iterationsWithoutImprovement: 20000);

            var key = hillClimber.SearchForKey(cipherText);

            return (key, Decrypt(cipherText, key));
        }
    }

    static class GridMutations
    {
        public static string Reverse(string s)
        {
            var c = s.ToCharArray();

            Array.Reverse(c);

            return new string(c);
        }

        public static string FlipDiagonally(string s)
        {
            var c = s.ToCharArray();

            for (int row = 0; row < 5; row++)
            {
                for (int column = row + 1; column < 5; column++)
                {
                    var firstIndex = row * 5 + column;
                    var secondIndex = column * 5 + row;

                    (c[firstIndex], c[secondIndex]) = (c[secondIndex], c[firstIndex]);
                }
            }

            return new string(c);
        }

        public static string FlipHorizontally(string s)
        {
            var c = s.ToCharArray();

            for (int column = 0; column < 2; column++)
            {
                var oppositeColumn = 5 - column - 1;

                for (int row = 0; row < 5; row++)
                {
                    var firstIndex = row * 5 + column;
                    var secondIndex = row * 5 + oppositeColumn;

                    (c[firstIndex], c[secondIndex]) = (c[secondIndex], c[firstIndex]); 
                }
            }

            return new string(c);
        }

        public static string FlipVertically(string s)
        {
            var c = s.ToCharArray();

            for (int row = 0; row < 2; row++)
            {
                var oppositeRow = 5 - row - 1;

                for (int column = 0; column < 5; column++)
                {
                    var firstIndex = row * 5 + column;
                    var secondIndex = oppositeRow * 5 + column;

                    (c[firstIndex], c[secondIndex]) = (c[secondIndex], c[firstIndex]);
                }
            }

            return new string(c);
        }

        public static string ReverseRow(Random random, string s)
        {
            var key = s.ToCharArray();
            var newKey = s.ToCharArray();

            var row = random.Next(5);

            for (int column = 0; column < 5; column++)
            {
                newKey[row * 5 + column] = key[row * 5 + (5 - column - 1)];
            }

            return new string(newKey);
        }

        public static string ReverseColumn(Random random, string s)
        {
            var key = s.ToCharArray();
            var newKey = s.ToCharArray();

            var column = random.Next(5);

            for (int row = 0; row < 5; row++)
            {
                newKey[row * 5 + column] = key[(5 - row - 1) * 5 + column];
            }

            return new string(newKey);
        }

        public static string RollRow(Random random, string s)
        {
            var key = s.ToCharArray();
            var newKey = s.ToCharArray();

            var row = random.Next(5);
            var shift = random.Next(1, 5);

            for (int column = 0; column < 5; column++)
            {
                newKey[row * 5 + column] = key[row * 5 + ((column + shift) % 5)];
            }

            return new string(newKey);
        }

        public static string RollColumn(Random random, string s)
        {
            var key = s.ToCharArray();
            var newKey = s.ToCharArray();

            var column = random.Next(5);
            var shift = random.Next(1, 5);

            for (int row = 0; row < 5; row++)
            {
                newKey[row * 5 + column] = key[((row + shift) % 5) * 5 + column];
            }

            return new string(newKey);
        }

        public static string SwitchRows(Random random, string s)
        {
            var (first, second) = NumberUtils.GenerateRandomNumberPair(random, 5);

            var c = s.ToCharArray();

            for (int column = 0; column < 5; column++)
            {
                var firstIndex = first * 5 + column;
                var secondIndex = second * 5 + column;

                (c[firstIndex], c[secondIndex]) = (c[secondIndex], c[firstIndex]);
            }

            return new string(c);
        }

        public static string SwitchColumns(Random random, string s)
        {
            var (first, second) = NumberUtils.GenerateRandomNumberPair(random, 5);

            var c = s.ToCharArray();

            for (int row = 0; row < 5; row++)
            {
                var firstIndex = row * 5 +  first;
                var secondIndex = row * 5 + second;

                (c[firstIndex], c[secondIndex]) = (c[secondIndex], c[firstIndex]);
            }

            return new string(c);
        }

        public static string SwitchLetters(Random random, string s)
        {
            var (first, second) = NumberUtils.GenerateRandomNumberPair(random, s.Length);

            var c = s.ToCharArray();

            (c[first], c[second]) = (c[second], c[first]);

            return new string(c);
        }
    }
}
