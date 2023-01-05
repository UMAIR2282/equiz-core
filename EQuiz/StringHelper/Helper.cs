using System.Security.Cryptography;
using System.Text;

namespace EQuiz.StringHelper
{
    public class Helper
    {
        private static Random random = new Random();

        public static string RandomString(int length)
        {
            //const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            //int charLength = (length / 2);
            //var str = new string(Enumerable.Repeat(chars, charLength)
            //    .Select(s => s[random.Next(s.Length)]).ToArray());

            var smallchars = "abcdefghijklmnopqrstuvwxyz";
            int charSmallLength = length;
            var str = new string(Enumerable.Repeat(smallchars, charSmallLength)
                .Select(s => s[random.Next(s.Length)]).ToArray());


            var numbers = "1234567890";
            int numberLength = 4;
            str += new string(Enumerable.Repeat(numbers, numberLength)
                .Select(s => s[random.Next(s.Length)]).ToArray());

            return str;
        }

        public static string RandomIdString(int length)
        {
            //const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            //int charLength = (length / 2);
            //var str = new string(Enumerable.Repeat(chars, charLength)
            //    .Select(s => s[random.Next(s.Length)]).ToArray());

            var smallchars = "abcdefghijklmnopqrstuvwxyz1234567890";
            int charSmallLength = length;
            var str = new string(Enumerable.Repeat(smallchars, charSmallLength)
                .Select(s => s[random.Next(s.Length)]).ToArray());

            return str;
        }
    }

    public class KeyGenerator
    {
        internal static readonly char[] chars =
            "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890".ToCharArray();

        public static string GetUniqueKey(int size)
        {
            byte[] data = new byte[4 * size];
            using (var crypto = RandomNumberGenerator.Create())
            {
                crypto.GetBytes(data);
            }
            StringBuilder result = new StringBuilder(size);
            for (int i = 0; i < size; i++)
            {
                var rnd = BitConverter.ToUInt32(data, i * 4);
                var idx = rnd % chars.Length;

                result.Append(chars[idx]);
            }

            return result.ToString();
        }

        public static string GetUniqueKeyOriginal_BIASED(int size)
        {
            char[] chars =
                "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890".ToCharArray();
            byte[] data = new byte[size];
            using (RNGCryptoServiceProvider crypto = new RNGCryptoServiceProvider())
            {
                crypto.GetBytes(data);
            }
            StringBuilder result = new StringBuilder(size);
            foreach (byte b in data)
            {
                result.Append(chars[b % (chars.Length)]);
            }
            return result.ToString();
        }
    }
}
