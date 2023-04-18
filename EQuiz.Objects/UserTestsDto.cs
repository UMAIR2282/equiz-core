using System.Text.Json.Serialization;

namespace EQuiz.Objects
{
    public class UserTestsDto
    {
        public string? message { get; set; }
        public string? status { get; set; }
        public List<UserTest>? tests { get; set; }
    }

    public class UserTestDetailDto
    {
        public UserTest? test { get; set; }
        public dynamic? response { get; set; }
        public string? status_code { get; set; }
        public string? resultFile { get; set; }
        public string? message { get; set; }
        public string? token { get; set; }
        public int? total { get; set; }

        public string? serverDateTime { get; set; }
    }

    public class FrontEndTestDetailDto
    {
        public TestDetail? test { get; set; }
        public List<Question>? questions { get; set; }
        public dynamic? response { get; set; }
        public string? status_code { get; set; }
        public string? resultFile { get; set; }
        public string? message { get; set; }
        public string? token { get; set; }
        public int? total { get; set; }

        public string? serverDateTime { get; set; }
    }

    public class UserTestDataDto
    {
        public string? token { get; set; }
        public string? name { get; set; }
        public dynamic? submission { get; set; }
        
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public dynamic? overallPerformance { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<BaseVisualizationQuestionDto>? questions { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? totalNumOfQuestions { get; set; }
    }

    public class UserTestDataResponseDto
    {
        public UserTestDataDto? data { get; set; }

        public string? status_code { get; set; }

        public string? message { get; set; }

        public DateTime? serverDateTime { get; set; }
    }
}
