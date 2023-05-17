using EQuiz.Objects;

namespace EQuiz.BAL.Services
{
    public class GamificationAnalyzer : BaseAnalyzer
    {
        private List<decimal> _participantsScore = new List<decimal> { };
        private List<int> _numOfAttemps = new List<int> { };
        private decimal _totalScore = 0.0M;
        private Dictionary<string, int> _commonMistakes = new Dictionary<string, int>();
        private Dictionary<string, int> _firstWrongAttempt = new Dictionary<string, int>();

        public decimal AverageScore { get => _totalScore / _questionResponseList.Count; }
        public ScoreChart? ScoreChart { get => new ScoreChart(_participantsScore.GroupBy(i => i)); }
        public CommonMistakes? CommonMistakes { get => new CommonMistakes(_commonMistakes); }
        public FirstWrongAttempt? FirstWrongAttempt { get => new FirstWrongAttempt(_firstWrongAttempt); }
        public TotalNumOfAttempts? TotalNumOfAttempts { get => new TotalNumOfAttempts(_numOfAttemps.GroupBy(i => i)); }

        public GamificationAnalyzer(ICollection<UserTestQuestion> questionResponseList, Test test)
            : base(questionResponseList, test)
        {
            _questionResponseList = questionResponseList;
        }

        public async override Task Analyze()
        {
            await Task.Run(() =>
            {
                _questionResponseList.ToList().ForEach(response =>
                {
                    _totalScore += response.gainScore.GetValueOrDefault();
                    _participantsScore.Add(response.gainScore.GetValueOrDefault());
                    _numOfAttemps.Add((response.attemptedChoices?.Count ?? 0) + (!string.IsNullOrEmpty(response.answer) ? 1 : 0));
                    response.attemptedChoices?.ToList().ForEach(choice =>
                    {
                        if (!_commonMistakes.ContainsKey(choice.item))
                        {
                            _commonMistakes[choice.item] = 0;
                        }
                        _commonMistakes[choice.item] += 1;
                    });
                    var firstAttempt = response.attemptedChoices?.ToList().FirstOrDefault();
                    if (firstAttempt != null)
                    {
                        if (!_firstWrongAttempt.ContainsKey(firstAttempt.item))
                        {
                            _firstWrongAttempt[firstAttempt.item] = 0;
                        }
                        _firstWrongAttempt[firstAttempt.item] += 1;
                    }
                });
            });
        }

        public override GamificationQuestionDto Question()
        {
            return new GamificationQuestionDto
            {
                Score = this.Score,
                AverageScore = Math.Round(this.AverageScore, 2),
                TotalNumOfAttempts = this.TotalNumOfAttempts,
                CommonMistakes = this.CommonMistakes,
                ScoreChart = this.ScoreChart,
                FirstWrongAttempt = this.FirstWrongAttempt,
                InterfaceTag = this.InterfaceTag,
                SequenceId = this.SequenceId
            };
        }
    }
}