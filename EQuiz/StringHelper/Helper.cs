using EQuiz.Objects;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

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

        public static IEnumerable<string> SplitBy(string input, char separator, int n)
        {
            int lastindex = 0;
            int curr = 0;

            while (curr < input.Length)
            {
                int count = 0;
                while (curr < input.Length && count < n)
                {
                    if (input[curr++] == separator) count++;
                }
                yield return input.Substring(lastindex, curr - lastindex - (curr < input.Length ? 1 : 0));
                lastindex = curr;
            }
        }

        public static TestClassProps SplitTestName(string input)
        {
            TestClassProps testClassProps = new TestClassProps();
            try
            {

                string text = Regex.Match(input, @"^[^0-9]*").Value;

                string yearTitle = text.Trim().Split(' ').LastOrDefault();

                var name = text.Replace(yearTitle, string.Empty).Trim();

                var remainingString = input.Replace(name, string.Empty).Trim();


                //string name = input.Substring(0, input.IndexOf(' '));
                //string remainingStr = input.Substring(input.IndexOf(' ') + 1);

                var strSplit = SplitBy(remainingString, ' ', 2).ToList();

                testClassProps.Name = name;
                testClassProps.YearStr = strSplit != null && strSplit.Count > 0 ? strSplit[0] : null;
                testClassProps.ClassStr = strSplit != null && strSplit.Count > 1 ? strSplit[1] : null;
                testClassProps.BlockStr = strSplit != null && strSplit.Count > 2 ? strSplit[2] : null;
                return testClassProps;
            }
            catch (Exception ex)
            {
                testClassProps = new TestClassProps();
                return testClassProps;
            }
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
