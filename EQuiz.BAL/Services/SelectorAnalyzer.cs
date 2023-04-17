using EQuiz.Objects;

namespace EQuiz.BAL.Services
{
    public class SelectorAnalyzer : BaseAnalyzer
    {
        private List<decimal> _participantsScore = new List<decimal> { };
        private decimal _totalScore = 0.0M;
        private Dictionary<string, int> _commonMistakes = new Dictionary<string, int>();
        //private Test _test;

        public int CorrectAnswer { get; set; }
        public int WrongAnswer { get; set; }
        public decimal AverageScore { get => _totalScore / _questionResponseList.Count; }
        public SelectorResult? SelectorResult { get => new SelectorResult(CorrectAnswer, WrongAnswer); }
        public CommonMistakes? CommonMistakes { get => new CommonMistakes(_commonMistakes); }

        public SelectorAnalyzer(ICollection<UserTestQuestion> questionResponseList, Test test)
            : base(questionResponseList, test)
        {
            _questionResponseList = questionResponseList;
            _test = test;
        }
        public async override Task Analyze()
        {
            await Task.Run(() =>
            {
                _questionResponseList.ToList().ForEach(response =>
                {
                    _totalScore += response.score;
                    _participantsScore.Add(response.score);

                    if (!string.IsNullOrEmpty(response.answer))
                    {
                        AddCommonMistake(response.answer);
                    }


                    string? corrAns = string.Empty;
                    var question = _test.questions.FirstOrDefault(x => x.sequenceId == response.randomizedSequenceId);
                    if (question != null)
                    {
                        corrAns = question.wordItems?.name?[0].ToString().ToLower();
                    }
                    if (!string.IsNullOrEmpty(corrAns) && !string.IsNullOrEmpty(response.answer) && corrAns.Equals(response.answer.ToLower()))
                    {
                        CorrectAnswer++;
                    }
                    else
                    {
                        WrongAnswer++;
                    }
                });
            });
        }

        private void AddCommonMistake(string answer)
        {
            if (!_commonMistakes.ContainsKey(answer))
            {
                _commonMistakes[answer] = 0;
            }
            _commonMistakes[answer] += 1;
        }

        public SelectorQuestionDto Question()
        {
            return new SelectorQuestionDto
            {
                Score = this.Score,
                AverageScore = this.AverageScore,
                CommonMistakes = this.CommonMistakes,
                SelectorResult = this.SelectorResult
            };
        }
    }
}