using EQuiz.Objects;

namespace EQuiz.BAL.Services
{
    public class RhymificationAnalyzer : BaseAnalyzer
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

        public RhymificationAnalyzer(ICollection<UserTestQuestion> questionResponseList, Test test)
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
                    var question = _test.questions.FirstOrDefault(x => x.sequenceId == response.randomizedSequenceId);
                    var correctAnsCount = 0;
                    foreach (var pair in response.pairs)
                    {
                        var quesPair = question.pairs.Where(x => x.sequenceId == pair.sequenceId).FirstOrDefault();

                        var givenanswer = response.answers != null && response.answers.Count > 0 ? response.answers.Where(x => x.randomizedSequenceId == pair.sequenceId).FirstOrDefault() : null;
                        //if (givenanswer != null && !string.IsNullOrWhiteSpace(givenanswer.chosenAnswer))
                        //{
                        //    pair.hasAnswered = true;
                        //    //response.answer = GetBool(givenanswer.chosenAnswer.ToLower()).ToString();
                        //}
                        if (givenanswer != null && quesPair.isRhymed == GetBool(givenanswer.chosenAnswer.ToLower()))
                        {
                            pair.isCorrect = true;
                            correctAnsCount++;
                        }
                        else
                        {
                            pair.isCorrect = false;
                            AddCommonMistake(quesPair.firstName + "/" + quesPair.secondName + ":" + givenanswer.chosenAnswer.ToLower());
                        }
                    }
                    _totalScore += response.score;
                    _participantsScore.Add(response.score);
                    if (correctAnsCount == question.pairs.Count)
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

        private static bool GetBool(string condition)
        {
            return condition.ToLower() == "yes";
        }

        public RhymificationQuestionDto Question()
        {
            return new RhymificationQuestionDto
            {
                Score = this.Score,
                AverageScore = this.AverageScore,
                CommonMistakes = this.CommonMistakes,
            };
        }
    }
}