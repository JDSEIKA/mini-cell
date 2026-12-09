using System;
using System.Security.Cryptography;
using System.Text;

namespace MiniCell
{
    /// <summary>Protección de estructura de Excel: SHA-512 con sal e iteraciones.</summary>
    internal static class PasswordProtection
    {
        public const int SpinCount = 100000;
        public const int MaxSpinCount = 200000;

        public static void Create(string password, out string hashBase64, out string saltBase64)
        {
            byte[] salt = new byte[16];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            hashBase64 = Convert.ToBase64String(Compute(password, salt, SpinCount));
            saltBase64 = Convert.ToBase64String(salt);
        }

        public static bool Verify(string password, string hashBase64, string saltBase64, int spinCount)
        {
            try
            {
                byte[] expected = Convert.FromBase64String(hashBase64 ?? "");
                byte[] salt = Convert.FromBase64String(saltBase64 ?? "");
                byte[] actual = Compute(password, salt, spinCount <= 0 ? SpinCount : Math.Min(spinCount, MaxSpinCount));
                if (actual.Length != expected.Length) return false;
                int diff = 0;
                for (int i = 0; i < actual.Length; i++) diff |= actual[i] ^ expected[i];
                return diff == 0;
            }
            catch (Exception) { return false; }
        }

        private static byte[] Compute(string password, byte[] salt, int spinCount)
        {
            byte[] pw = Encoding.Unicode.GetBytes(password ?? "");
            byte[] input = new byte[salt.Length + pw.Length];
            Buffer.BlockCopy(salt, 0, input, 0, salt.Length);
            Buffer.BlockCopy(pw, 0, input, salt.Length, pw.Length);
            byte[] hash = SHA512(input);
            byte[] counter = new byte[4];
            for (int i = 0; i < spinCount; i++)
            {
                counter[0] = (byte)i; counter[1] = (byte)(i >> 8);
                counter[2] = (byte)(i >> 16); counter[3] = (byte)(i >> 24);
                byte[] block = new byte[hash.Length + 4];
                Buffer.BlockCopy(hash, 0, block, 0, hash.Length);
                Buffer.BlockCopy(counter, 0, block, hash.Length, 4);
                hash = SHA512(block);
            }
            return hash;
        }

        private static byte[] SHA512(byte[] data)
        {
            using (SHA512 sha = System.Security.Cryptography.SHA512.Create()) return sha.ComputeHash(data);
        }
    }
}
