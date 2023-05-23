using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EQuiz.Objects
{
    public static class ConfigFile
    {
        public static string eQuizAPIBase { get; set; } = null!;
        public static string ResourcesRootFolder { get; set; } = null!;
        public static string AudioRootFolder { get; set; } = null!;
        public static string TestResultsFolder { get; set; } = null!;
        public static string AuthEncrptionKey { get; set; } = null!;
    }
}
