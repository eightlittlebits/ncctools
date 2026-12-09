using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NCCTools.Ciphers
{
    internal interface ICipher<T>
    {
        public string Encrypt(string plainText, T key);
        public string Decrypt(string cipherText, T key);

        //public T GenerateCandidateKey(T key);

        public (T key, string plainText) Solve(string cipherText);
    }
}
