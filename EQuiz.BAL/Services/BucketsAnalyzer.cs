using EQuiz.Objects;

namespace EQuiz.BAL.Services
{
    public class BucketsAnalyzer : BaseAnalyzer
    {

        private List<decimal> _participantsScore = new List<decimal> { };
        private decimal _totalScore = 0.0M;
        private Dictionary<DNDBucketSerial, Dictionary<int, int>> _firstWrongAttempt = new Dictionary<DNDBucketSerial, Dictionary<int, int>>
        {
            [DNDBucketSerial.First] = new Dictionary<int, int>(),
            [DNDBucketSerial.Second] = new Dictionary<int, int>(),
            [DNDBucketSerial.Third] = new Dictionary<int, int>(),
            [DNDBucketSerial.Fourth] = new Dictionary<int, int>()
        };
        private Dictionary<DNDBucketSerial, Dictionary<int, int>> _commonMistakes = new Dictionary<DNDBucketSerial, Dictionary<int, int>>
        {
            [DNDBucketSerial.First] = new Dictionary<int, int>(),
            [DNDBucketSerial.Second] = new Dictionary<int, int>(),
            [DNDBucketSerial.Third] = new Dictionary<int, int>(),
            [DNDBucketSerial.Fourth] = new Dictionary<int, int>()
        };
        private Dictionary<DNDBucketSerial, List<int>> _numOfAttemps = new Dictionary<DNDBucketSerial, List<int>>
        {
            [DNDBucketSerial.First] = new List<int>(),
            [DNDBucketSerial.Second] = new List<int>(),
            [DNDBucketSerial.Third] = new List<int>(),
            [DNDBucketSerial.Fourth] = new List<int>()
        };

        private List<Tuple<int, string>>? _answerChoices;
        private List<Tuple<int, string>>? AnswerChoices
        {
            get
            {
                var question = _test.questions.FirstOrDefault(x => x.sequenceId == _questionResponseList.ToList()[0].randomizedSequenceId);
                if (_answerChoices == null && question != null)
                {
                    _answerChoices = question.firstHeaderItems.Select(x => Tuple.Create(x.sequenceId, x.name))
                                        .Concat(question.secondHeaderItems.Select(x => Tuple.Create(x.sequenceId, x.name)) ?? new List<Tuple<int, string>>())
                                        .Concat(question.thirdHeaderItems?.Select(x => Tuple.Create(x.sequenceId, x.name)) ?? new List<Tuple<int, string>>())
                                        .Concat(question.fourthHeaderItems?.Select(x => Tuple.Create(x.sequenceId, x.name)) ?? new List<Tuple<int, string>>())
                                        .Concat(question.incorrectHeaderItems?.Select(x => Tuple.Create(x.sequenceId, x.name)) ?? new List<Tuple<int, string>>())
                                        .ToList();
                }
                return _answerChoices;
            }
        }

        public decimal AverageScore { get => _totalScore / _questionResponseList.Count; }
        public ScoreChart? ScoreChart { get => new ScoreChart(_participantsScore.GroupBy(i => i)); }

        public CommonMistakes? FirstBucketCommonMistakes
        {
            get
            {
                Dictionary<string, int>? dict = GetCommonMistakesLabelMap(DNDBucketSerial.First);
                if (dict == null) return null;
                return new CommonMistakes(dict);
            }
        }

        public CommonMistakes? SecondBucketCommonMistakes
        {
            get
            {
                Dictionary<string, int>? dict = GetCommonMistakesLabelMap(DNDBucketSerial.Second);
                if (dict == null) return null;
                return new CommonMistakes(dict);
            }
        }


        public CommonMistakes? ThirdBucketCommonMistakes
        {
            get
            {
                Dictionary<string, int>? dict = GetCommonMistakesLabelMap(DNDBucketSerial.Third);
                if (dict == null) return null;
                return new CommonMistakes(dict);
            }
        }

        public CommonMistakes? FourthBucketCommonMistakes
        {
            get
            {
                Dictionary<string, int>? dict = GetCommonMistakesLabelMap(DNDBucketSerial.Fourth);
                if (dict == null) return null;
                return new CommonMistakes(dict);
            }
        }


        public FirstWrongAttempt? FirstBucketFirstWrongAttempt
        {
            get
            {
                Dictionary<string, int>? dict = GetFirstWrongAttemptLabelMap(DNDBucketSerial.First);
                if (dict == null) return null;
                return new FirstWrongAttempt(dict);
            }
        }

        public FirstWrongAttempt? SecondBucketFirstWrongAttempt
        {
            get
            {
                Dictionary<string, int>? dict = GetFirstWrongAttemptLabelMap(DNDBucketSerial.Second);
                if (dict == null) return null;
                return new FirstWrongAttempt(dict);
            }
        }

        public FirstWrongAttempt? ThirdBucketFirstWrongAttempt
        {
            get
            {
                Dictionary<string, int>? dict = GetFirstWrongAttemptLabelMap(DNDBucketSerial.Third);
                if (dict == null) return null;
                return new FirstWrongAttempt(dict);
            }
        }

        public FirstWrongAttempt? FourthBucketFirstWrongAttempt
        {
            get
            {
                Dictionary<string, int>? dict = GetFirstWrongAttemptLabelMap(DNDBucketSerial.Fourth);
                if (dict == null) return null;
                return new FirstWrongAttempt(dict);
            }
        }

        public TotalNumOfAttempts? FirstBucketTotalNumOfAttempts { get => new TotalNumOfAttempts(_numOfAttemps[DNDBucketSerial.First].GroupBy(i => i)); }
        public TotalNumOfAttempts? SecondBucketTotalNumOfAttempts { get => new TotalNumOfAttempts(_numOfAttemps[DNDBucketSerial.Second].GroupBy(i => i)); }
        public TotalNumOfAttempts? ThirdBucketTotalNumOfAttempts { get => new TotalNumOfAttempts(_numOfAttemps[DNDBucketSerial.Third].GroupBy(i => i)); }
        public TotalNumOfAttempts? FourthBucketTotalNumOfAttempts { get => new TotalNumOfAttempts(_numOfAttemps[DNDBucketSerial.Fourth].GroupBy(i => i)); }

        public BucketsAnalyzer(ICollection<UserTestQuestion> questionResponseList, Test test)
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
                    _totalScore += response.score;
                    _participantsScore.Add(response.score);
                    var bucketToNumAttemps = new Dictionary<DNDBucketSerial, int>
                    {
                        [DNDBucketSerial.First] = (response.firstHeaderTags?.Count ?? 0),
                        [DNDBucketSerial.Second] = (response.secondHeaderTags?.Count ?? 0),
                        [DNDBucketSerial.Third] = (response.thirdHeaderTags?.Count ?? 0),
                        [DNDBucketSerial.Fourth] = (response.fourthHeaderTags?.Count ?? 0)
                    };

                    response.incorrectTagsDNDBucket?.ToList().ForEach(choice =>
                    {
                        InsertItemIntoRespectiveBucket(_commonMistakes, choice);
                        bucketToNumAttemps[(DNDBucketSerial)BucketNumber(choice.bucketNumber)] += 1;
                    });

                    var firstAttempt = response.incorrectTagsDNDBucket?.FirstOrDefault();
                    if (firstAttempt != null)
                    {
                        InsertItemIntoRespectiveBucket(_firstWrongAttempt, firstAttempt);
                    }

                    foreach (DNDBucketSerial key in bucketToNumAttemps.Keys)
                    {
                        _numOfAttemps[key].Add(bucketToNumAttemps[key]);
                    }
                });
            });
        }

        private static void InsertItemIntoRespectiveBucket(Dictionary<DNDBucketSerial, Dictionary<int, int>> _dictMap, incorrectTagsDNDBucket? firstAttempt)
        {
            if (firstAttempt == null) return;
            //if (!_dictMap.ContainsKey(firstAttempt.BucketNumber))
            //{
            //    _dictMap[firstAttempt.BucketNumber] = new Dictionary<int, int>();
            if (!_dictMap[(DNDBucketSerial)BucketNumber(firstAttempt.bucketNumber)].ContainsKey(firstAttempt.randomizedSequenceId))
            {
                _dictMap[(DNDBucketSerial)BucketNumber(firstAttempt.bucketNumber)][firstAttempt.randomizedSequenceId] = 0;
            }
            //}
            _dictMap[(DNDBucketSerial)BucketNumber(firstAttempt.bucketNumber)][firstAttempt.randomizedSequenceId] += 1;
        }

        private Dictionary<string, int>? GetCommonMistakesLabelMap(DNDBucketSerial sr)
        {
            if (AnswerChoices == null) return null;

            var dict = new Dictionary<string, int>();
            foreach (int key in _commonMistakes[sr].Keys)
            {
                string? corrName = AnswerChoices.FirstOrDefault(x => x.Item1 == key)?.Item2;
                if (!string.IsNullOrEmpty(corrName))
                {
                    dict[corrName] = _commonMistakes[sr][key];
                }
            }

            return dict;
        }

        private Dictionary<string, int>? GetFirstWrongAttemptLabelMap(DNDBucketSerial sr)
        {
            if (AnswerChoices == null) return null;

            var dict = new Dictionary<string, int>();
            foreach (int key in _firstWrongAttempt[sr].Keys)
            {
                string? corrName = AnswerChoices.FirstOrDefault(x => x.Item1 == key)?.Item2;
                if (!string.IsNullOrEmpty(corrName))
                {
                    dict[corrName] = _firstWrongAttempt[sr][key];
                }
            }

            return dict;
        }

        public BucketQuestionDto Question()
        {
            return new BucketQuestionDto
            {
                Score = this.Score,
                AverageScore = this.AverageScore,
                FirstBucketCommonMistakes = this.FirstBucketCommonMistakes,
                SecondBucketCommonMistakes = this.SecondBucketCommonMistakes,
                ThirdBucketCommonMistakes = this.ThirdBucketCommonMistakes,
                FourthBucketCommonMistakes = this.FourthBucketCommonMistakes,
                ScoreChart = this.ScoreChart,
                FirstBucketFirstWrongAttempt = this.FirstBucketFirstWrongAttempt,
                SecondBucketFirstWrongAttempt = this.SecondBucketFirstWrongAttempt,
                ThirdBucketFirstWrongAttempt = this.ThirdBucketFirstWrongAttempt,
                FourthBucketFirstWrongAttempt = this.FourthBucketFirstWrongAttempt,
                FirstBucketTotalNumOfAttempts = this.FirstBucketTotalNumOfAttempts,
                SecondBucketTotalNumOfAttempts = this.SecondBucketTotalNumOfAttempts,
                ThirdBucketTotalNumOfAttempts = this.ThirdBucketTotalNumOfAttempts,
                FourthBucketTotalNumOfAttempts = this.FourthBucketTotalNumOfAttempts
            };
        }

        public static int BucketNumber(string bucket)
        {
            switch (bucket.ToLower())
            {
                case "1":
                    return 1;
                case "2":
                    return 2;
                case "3":
                    return 3;
                case "4":
                    return 4;

                case "first":
                    return 1;
                case "second":
                    return 2;
                case "third":
                    return 3;
                case "fourth":
                    return 4;
                default:
                    return 0;
            }
        }
    }
}

