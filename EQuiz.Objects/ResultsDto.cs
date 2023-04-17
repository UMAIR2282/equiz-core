namespace EQuiz.Objects
{

    public class VisualizationResultsDto
    {
        public OverallPerformance? OverallPerformance { get; set; }

        public Submission? Submission { get; set; }
        public string? TestName { get; set; }
        public List<BaseVisualizationQuestionDto>? Questions { get; set; }
    }
}
