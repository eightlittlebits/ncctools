using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NCCTools.Utilities
{
    internal class IterTools
    {
        // https://en.wikipedia.org/wiki/Heap%27s_algorithm
        public static IEnumerable<T[]> Permutations<T>(T[] array)
        {
            int n = array.Length;
            int[] c = new int[n];

            yield return array;

            int i = 1;
            while (i < n)
            {
                if (c[i] < i)
                {
                    if (i % 2 == 0)
                        Swap(ref array[0], ref array[i]);
                    else
                        Swap(ref array[c[i]], ref array[i]);

                    yield return array;

                    c[i]++;
                    i = 1;
                }
                else
                {
                    c[i] = 0;
                    i += 1;
                }
            }
        }

        static void Swap<T>(ref T a, ref T b)
        {
            (b, a) = (a, b);
        }
    }
}
