using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NCCTools.Utilities
{
    internal class NumberUtils
    {
        public static (int, int) GenerateRandomNumberPair(Random random, int maximum)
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
}
