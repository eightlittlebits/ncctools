using NCCTools.Ciphers;

namespace NCCTools
{
    class HillClimber<T>
    {
        private readonly IClimbableCipher<T> _cipher;
        private readonly IScoringMethod _scorer;
        private readonly int _restartCount;
        private readonly int _iterationsWithoutImprovement;

        private readonly Random _random;

        public HillClimber(IClimbableCipher<T> cipher, IScoringMethod scorer, int restartCount = 50, int iterationsWithoutImprovement = 10000)
        {
            _cipher = cipher;
            _scorer = scorer;
            _restartCount = restartCount;
            _iterationsWithoutImprovement = iterationsWithoutImprovement;

            _random = new Random();
        }

        public T SearchForKey(string text)
        {
            var normalized = Analysis.NormalizeWithDigits(text);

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

                    var candidatePlainText = _cipher.Decrypt(normalized, candidateKey);
                    var candidateScore = _scorer.ScoreText(candidatePlainText);

                    if (candidateScore > currentScore)
                    {
                        currentKey= candidateKey;
                        currentScore = candidateScore;
                        failedIterations = 0;

                        if (candidateScore > bestRestartScore)
                        {
                            //Console.WriteLine($"RESTART: {candidateKey} ({candidateScore})");
                            bestRestartKey = candidateKey;
                            bestRestartScore = candidateScore;
                        }
                    }
                    else
                        failedIterations++;
                }

                if (bestRestartScore > bestOverallScore)
                {
                    Console.WriteLine($"OVERALL: {bestRestartKey} ({bestRestartScore})");
                    bestOverallKey = bestRestartKey;
                    bestOverallScore = bestRestartScore;
                }
            }

            return bestOverallKey;
        }
    }
}
