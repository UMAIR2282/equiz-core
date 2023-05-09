using System.Text.Json.Serialization;
namespace EQuiz.Objects
{
    public class BaseVisualizationQuestionDto
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public decimal Score { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public decimal AverageScore { get; set; }
    }

    public class SelectorQuestionDto : BaseVisualizationQuestionDto
    {
        public SelectorResult? SelectorResult { get; set; }
        public CommonMistakes? CommonMistakes { get; set; }
    }

    public class GamificationQuestionDto : BaseVisualizationQuestionDto
    {
        public ScoreChart? ScoreChart { get; set; }
        public TotalNumOfAttempts? TotalNumOfAttempts { get; set; }
        public FirstWrongAttempt? FirstWrongAttempt { get; set; }
        public CommonMistakes? CommonMistakes { get; set; }
    }

    public class DopplerQuestionDto : BaseVisualizationQuestionDto
    {
        public ScoreChart? ScoreChart { get; set; }
        public TotalNumOfAttempts? TotalNumOfAttempts { get; set; }
        public FirstWrongAttempt? FirstWrongAttempt { get; set; }
        public CommonMistakes? CommonMistakes { get; set; }
    }

    public class RhymificationQuestionDto : BaseVisualizationQuestionDto
    {
        public CommonMistakes? CommonMistakes { get; set; }
    }

    public class BucketQuestionDto : BaseVisualizationQuestionDto
    {
        public ScoreChart? ScoreChart { get; set; }
        public TotalNumOfAttempts? FirstBucketTotalNumOfAttempts { get; set; }
        public TotalNumOfAttempts? SecondBucketTotalNumOfAttempts { get; set; }
        public TotalNumOfAttempts? ThirdBucketTotalNumOfAttempts { get; set; }
        public TotalNumOfAttempts? FourthBucketTotalNumOfAttempts { get; set; }
        public FirstWrongAttempt? FirstBucketFirstWrongAttempt { get; set; }
        public FirstWrongAttempt? SecondBucketFirstWrongAttempt { get; set; }
        public FirstWrongAttempt? ThirdBucketFirstWrongAttempt { get; set; }
        public FirstWrongAttempt? FourthBucketFirstWrongAttempt { get; set; }

        public CommonMistakes? FirstBucketCommonMistakes { get; set; }
        public CommonMistakes? SecondBucketCommonMistakes { get; set; }
        public CommonMistakes? ThirdBucketCommonMistakes { get; set; }
        public CommonMistakes? FourthBucketCommonMistakes { get; set; }
    }
}