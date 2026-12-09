using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;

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

            StringBuilder result = new(plainText.Length);

            for (int i = 0; i < plainText.Length; i++)
            {
                char letter = plainText[i];

                if (char.IsAsciiLetter(letter))
                {
                    if (char.IsUpper(letter))
                        result.Append(key[letter - 'A']);
                    else if (char.IsLower(letter))
                        result.Append(char.ToLowerInvariant(key[letter - 'a']));
                }
                else
                    result.Append(letter);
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
            const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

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

        public static string InvertSubstitutionAlphabet(string alphabet)
        {
            char[] inverse = "ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray();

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
            char[] alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray();

            for (int i = alphabet.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (alphabet[i], alphabet[j]) = (alphabet[j], alphabet[i]);
            }

            return new string(alphabet);
        }

        public string MutateKey(Random random, string existingKey)
        {
            var (first, second) = GenerateRandomNumberPair(random, 26);

            var c = existingKey.ToCharArray();

            (c[first], c[second]) = (c[second], c[first]);

            return new string(c);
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
    }

    interface IClimbableCipher<T> : ICipher<T>
    {
        T GetInitialKey(string text);
        T GetRandomKey(Random random);
        T MutateKey(Random random, T existingKey);
    }

    interface IScoringMethod
    {
        double ScoreText(string text);
    }

    class HillClimber<T> 
    {
        private readonly IClimbableCipher<T> _cipher;
        private readonly IScoringMethod _scorer;
        private readonly int _restartCount;
        private readonly int _iterationsWithoutImprovement;

        private readonly Random _random;

        public HillClimber(IClimbableCipher<T> cipher, IScoringMethod scorer, int restartCount = 50, int iterationsWithoutImprovement = 20000)
        {
            _cipher = cipher;
            _scorer = scorer;
            _restartCount = restartCount;
            _iterationsWithoutImprovement = iterationsWithoutImprovement;

            _random = new Random();
        }

        public T SearchForKey(string text)
        {
            var normalized = Analysis.Normalize(text);

            T bestOverallKey = _cipher.GetRandomKey(_random);
            double bestOverallScore = _scorer.ScoreText(_cipher.Decrypt(normalized, bestOverallKey));

            for (int restart = 0; restart < _restartCount; restart++)
            {
                T currentKey = restart == 0 ? _cipher.GetInitialKey(normalized) : _cipher.GetRandomKey(_random);
                var currentScore = _scorer.ScoreText(_cipher.Decrypt(normalized, currentKey));

                var bestRestartKey = currentKey;
                var bestRestartScore = currentScore;

                var failedIterations = 0;

                while (failedIterations < _iterationsWithoutImprovement)
                {
                    T candidateKey = _cipher.MutateKey(_random, currentKey);

                    var candidateScore = _scorer.ScoreText(_cipher.Decrypt(normalized, candidateKey));

                    if (candidateScore > currentScore)
                    {
                        currentKey= candidateKey;
                        currentScore = candidateScore;
                        failedIterations = 0;

                        if (candidateScore > bestRestartScore)
                        {
                            bestRestartKey = candidateKey;
                            bestRestartScore = candidateScore;
                        }
                    }
                    else
                        failedIterations++;
                }

                if (bestRestartScore > bestOverallScore)
                {
                    bestOverallKey = bestRestartKey;
                    bestOverallScore = bestRestartScore;
                }
            }

            return bestOverallKey;
        }
    }
}
