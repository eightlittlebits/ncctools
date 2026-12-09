namespace NCCTools.Ciphers
{
    interface IClimbableCipher<T> : ICipher<T>
    {
        T GetInitialKey(string text);
        T GetRandomKey(Random random);
        T MutateKey(Random random, T existingKey);
    }
}
