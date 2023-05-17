using EQuiz.Objects;

namespace EQuiz.BAL.Services
{
    public class DopplerAnalyzer : BaseAnalyzer
    {
        private List<decimal> _participantsScore = new List<decimal> { };
        private List<int> _numOfAttemps = new List<int> { };
        private decimal _totalScore = 0.0M;
        private Dictionary<int, int> _commonMistakes = new Dictionary<int, int>();
        private Dictionary<int, int> _firstWrongAttempt = new Dictionary<int, int>();

        public decimal AverageScore { get => _totalScore / _questionResponseList.Count; }
        public ScoreChart? ScoreChart { get => new ScoreChart(_participantsScore.GroupBy(i => i)); }

        public CommonMistakes? CommonMistakes
        {
            get
            {
                var dict = new Dictionary<string, int>();
                foreach (int key in _commonMistakes.Keys)
                {
                    string? corrName = string.Empty;
                    //var question = _test.questions.FirstOrDefault(x => x.sequenceId == _questionResponseList.ToList()[0].randomizedSequenceId);
                    var question = _questionResponseList.ToList()[0];
                    if (question?.targetItems != null)
                    {
                        corrName = question.targetItems.FirstOrDefault(x => x.sequenceId == key)?.name.ToString().ToLower();
                    }
                    if (!string.IsNullOrEmpty(corrName))
                    {
                        dict[corrName] = _commonMistakes[key];
                    }
                }
                return new CommonMistakes(dict);
            }
        }

        public FirstWrongAttempt? FirstWrongAttempt
        {
            get
            {
                var dict = new Dictionary<string, int>();
                foreach (int key in _firstWrongAttempt.Keys)
                {
                    string? corrName = string.Empty;
                    //var question = _test.questions.FirstOrDefault(x => x.sequenceId == _questionResponseList.ToList()[0].randomizedSequenceId);
                    var question = _questionResponseList.ToList()[0];
                    if (question.targetItems != null)
                    {
                        corrName = question.targetItems.FirstOrDefault(x => x.sequenceId == key)?.name.ToString().ToLower();
                    }
                    if (!string.IsNullOrEmpty(corrName))
                    {
                        dict[corrName] = _firstWrongAttempt[key];
                    }
                }
                return new FirstWrongAttempt(dict);
            }
        }
        public TotalNumOfAttempts? TotalNumOfAttempts { get => new TotalNumOfAttempts(_numOfAttemps.GroupBy(i => i)); }

        public DopplerAnalyzer(ICollection<UserTestQuestion> questionResponseList, Test test)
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
                    _numOfAttemps.Add((response.incorrectTagsDNDPlain?.Count ?? 0) + (response.targetTag?.Count ?? 0)); //Include both correct + incorrect as it doesnotmake sense to have complted something without 0 attempts
                    response.incorrectTagsDNDPlain?.ToList().ForEach(tag =>
                    {
                        if (!_commonMistakes.ContainsKey(tag.randomizedSequenceId))
                        {
                            _commonMistakes[tag.randomizedSequenceId] = 0;
                        }
                        _commonMistakes[tag.randomizedSequenceId] += 1;
                    });
                    var firstAttempt = response.incorrectTagsDNDPlain?.FirstOrDefault();
                    if (firstAttempt != null)
                    {
                        if (!_firstWrongAttempt.ContainsKey(firstAttempt.randomizedSequenceId))
                        {
                            _firstWrongAttempt[firstAttempt.randomizedSequenceId] = 0;
                        }
                        _firstWrongAttempt[firstAttempt.randomizedSequenceId] += 1;
                    }
                });
            });
        }

        public override DopplerQuestionDto Question()
        {
            return new DopplerQuestionDto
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