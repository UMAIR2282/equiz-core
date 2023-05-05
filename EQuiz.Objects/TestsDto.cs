using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson;
using System.Text.Json.Serialization;

namespace EQuiz.Objects
{
    public class TestsDto
    {
        public string? message { get; set; }
        public string? status_code { get; set; }
        public List<TestViewModel>? tests { get; set; }
    }

    public class TestDetailDto
    {
        public TestDTO? test { get; set; }
        public string? status_code { get; set; }
        public string? token { get; set; }
        public string? message { get; set; }
        public int? total { get; set; }

        public string? serverDateTime { get; set; }
    }

    public class TestDTO
    {
        public string? Id { get; set; }
        public string? name { get; set; }
        public string? token { get; set; }
        public DateTime? lastModifiedDate { get; set; }

        public DateTime? createdDate { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public AdditionalDetails? additionalDetails { get; set; }

        //[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<Question>? questions { get; set; }
    }
}
