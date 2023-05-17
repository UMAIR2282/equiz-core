using EQuiz.Objects;

namespace EQuiz.BAL.Services
{
    public class TestDataVisualization
    {
        public Submission? Submission { get; set; }
        public OverallPerformance? OverallPerformance { get; set; }
        public ICollection<BaseAnalyzer>? QuestionAnalyzers { get; set; }
    }

    public class BaseAnalyzer
    {

        protected ICollection<UserTestQuestion> _questionResponseList;
        private Question? _question;

        public Test _test;
        public InterfaceTags InterfaceTag { get; private set; }
        public int SequenceId { get; private set; }
        public decimal Score { get => _question?.score ?? 0.0M; }

        public BaseAnalyzer(IEnumerable<UserTestQuestion> questionResponseList, Test test)
        {
            _test = test;

            if (questionResponseList != null && questionResponseList.Count() > 0)
            {
                SequenceId = (int)questionResponseList.First().sequenceId;
                _question = test?.questions?.FirstOrDefault(x => x.sequenceId == SequenceId);
                InterfaceTag = _question.interfaceTag;
            }
        }
        public virtual async Task Analyze()
        {
            await Task.Run(() => { });
        }

        public virtual BaseVisualizationQuestionDto Question()
        {
            return new BaseVisualizationQuestionDto
            {
                Score = this.Score
            };
        }
    }
}