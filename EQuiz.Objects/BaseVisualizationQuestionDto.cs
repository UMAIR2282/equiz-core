using System.Text.Json.Serialization;
using EQuiz.Objects.Serializers;

namespace EQuiz.Objects
{
    public class BaseVisualizationQuestionDto
    {
        public int SequenceId { get; set; }
        [JsonConverter(typeof(InterfaceTagConverter))]
        public InterfaceTags InterfaceTag { get; set; }
        public decimal Score { get; set; }
        public decimal AverageScore { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SelectorResult? SelectorResult { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public CommonMistakes? CommonMistakes { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ScoreChart? ScoreChart { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public TotalNumOfAttempts? TotalNumOfAttempts { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public FirstWrongAttempt? FirstWrongAttempt { get; set; }


        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public TotalNumOfAttempts? FirstBucketTotalNumOfAttempts { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public TotalNumOfAttempts? SecondBucketTotalNumOfAttempts { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public TotalNumOfAttempts? ThirdBucketTotalNumOfAttempts { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public TotalNumOfAttempts? FourthBucketTotalNumOfAttempts { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public FirstWrongAttempt? FirstBucketFirstWrongAttempt { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public FirstWrongAttempt? SecondBucketFirstWrongAttempt { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public FirstWrongAttempt? ThirdBucketFirstWrongAttempt { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public FirstWrongAttempt? FourthBucketFirstWrongAttempt { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public CommonMistakes? FirstBucketCommonMistakes { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public CommonMistakes? SecondBucketCommonMistakes { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public CommonMistakes? ThirdBucketCommonMistakes { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public CommonMistakes? FourthBucketCommonMistakes { get; set; }


    }

    public class SelectorQuestionDto : BaseVisualizationQuestionDto
    {
    }

    public class GamificationQuestionDto : BaseVisualizationQuestionDto
    {
    }

    public class DopplerQuestionDto : BaseVisualizationQuestionDto
    {
    }

    public class RhymificationQuestionDto : BaseVisualizationQuestionDto
    {
    }

    public class BucketQuestionDto : BaseVisualizationQuestionDto
    {
    }
}