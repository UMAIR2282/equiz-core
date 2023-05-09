using System.Text.Json.Serialization;
namespace EQuiz.Objects
{
    public class VisualizationResultsDto
    {
        public OverallPerformance? OverallPerformance { get; set; }

        public Submission? Submission { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? TestName { get; set; }
        public List<BaseVisualizationQuestionDto>? Questions { get; set; }
    }
}
