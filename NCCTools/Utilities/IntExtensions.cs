using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NCCTools.Utilities
{
    internal static class IntExtensions
    {
        public static int Mod(this int x, int m)
        {
            return (x % m + m) % m;
        }
    }
}
