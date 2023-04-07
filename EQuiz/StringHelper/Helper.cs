using EQuiz.Objects;
using Irony.Parsing;
using Newtonsoft.Json.Linq;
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
                var msg = ex.Message;
                testClassProps = new TestClassProps();
                return testClassProps;
            }
        }

        
    }

    public class JsonHelper
    {
        public static Dictionary<string, object> DeserializeAndFlatten(string json)
        {
            Dictionary<string, object> dict = new Dictionary<string, object>();
            JToken token = JToken.Parse(json);
            FillDictionaryFromJToken(dict, token, "");
            return dict;
        }

        private static void FillDictionaryFromJToken(Dictionary<string, object> dict, JToken token, string prefix)
        {
            switch (token.Type)
            {
                case JTokenType.Object:
                    foreach (JProperty prop in token.Children<JProperty>())
                    {
                        FillDictionaryFromJToken(dict, prop.Value, Join(prefix, prop.Name));
                    }
                    break;

                case JTokenType.Array:
                    int index = 0;
                    foreach (JToken value in token.Children())
                    {
                        FillDictionaryFromJToken(dict, value, Join(prefix, index.ToString()));
                        index++;
                    }
                    break;

                default:
                    dict.Add(prefix, ((JValue)token).Value);
                    break;
            }
        }

        private static string Join(string prefix, string name)
        {
            return (string.IsNullOrEmpty(prefix) ? name : prefix + "." + name);
        }
    }



}
