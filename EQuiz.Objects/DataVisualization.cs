using System;
namespace EQuiz.Objects
{
    public class ScoreChart
    {
        private ICollection<decimal>? _scoreList;
        private ICollection<int>? _participantNum;
        private IEnumerable<IGrouping<decimal, decimal>>? _participantScoreByOccurence;

        public ScoreChart(IEnumerable<IGrouping<decimal, decimal>> participantScoreByOccurence)
        {
            _participantScoreByOccurence = participantScoreByOccurence ?? throw new ArgumentNullException(nameof(participantScoreByOccurence));
        }

        public ICollection<int>? Data
        {
            get
            {
                if (_participantScoreByOccurence != null && _participantNum == null)
                {
                    _participantNum = _participantScoreByOccurence.Select(x => x.Count()).ToList();
                }
                return _participantNum;
            }
            set
            {
                if (value != null && _participantNum == null)
                {
                    _participantNum = value;
                }
            }
        }

        public ICollection<decimal>? Labels
        {
            get
            {
                if (_scoreList == null && _participantScoreByOccurence != null)
                {
                    _scoreList = _participantScoreByOccurence.Select(x => x.Key).ToList();
                }
                return _scoreList;
            }
            set
            {
                if (value != null && _scoreList == null)
                {
                    _scoreList = value;
                }
            }
        }
    }

    public class CommonMistakes
    {
        private ICollection<string>? _scoreList;
        private ICollection<int>? _participantNum;
        private IDictionary<string, int>? _participantCommonMistakesByOccurence;
        private IDictionary<string, int>? _participantCommonMistakesByOccurenceTopFive;

        private const int ScaleRange = 5;

        public CommonMistakes(IDictionary<string, int> participantCommonMistakesByOccurence)
        {
            _participantCommonMistakesByOccurence = participantCommonMistakesByOccurence ?? throw new ArgumentNullException(nameof(participantCommonMistakesByOccurence)); ;
            _participantCommonMistakesByOccurenceTopFive = _participantCommonMistakesByOccurence.OrderByDescending(m => m.Value).Take(ScaleRange).ToDictionary(x => x.Key, x => x.Value);
        }

        public ICollection<int>? Data
        {
            get
            {
                if (_participantCommonMistakesByOccurenceTopFive != null && _participantNum == null)
                {
                    _participantNum = _participantCommonMistakesByOccurenceTopFive.Values.ToList();
                }
                return _participantNum;
            }
            set
            {
                if (value != null && _participantNum == null)
                {
                    _participantNum = value;
                }
            }
        }

        public ICollection<string>? Labels
        {
            get
            {
                if (_scoreList == null && _participantCommonMistakesByOccurenceTopFive != null)
                {
                    _scoreList = _participantCommonMistakesByOccurenceTopFive.Keys.ToList();
                }
                return _scoreList;
            }
            set
            {
                if (value != null && _scoreList == null)
                {
                    _scoreList = value;
                }
            }
        }

    }

    public class FirstWrongAttempt
    {
        private ICollection<string>? _scoreList;
        private ICollection<int>? _participantNum;
        private IDictionary<string, int>? _participantFirstWrongAttemptByOccurence;
        private IDictionary<string, int>? _participantFirstWrongAttemptByOccurenceTopFive;

        private const int ScaleRange = 5;

        public FirstWrongAttempt(IDictionary<string, int> participantFirstWrongAttemptByOccurence)
        {
            _participantFirstWrongAttemptByOccurence = participantFirstWrongAttemptByOccurence ?? throw new ArgumentNullException(nameof(participantFirstWrongAttemptByOccurence)); ;
            _participantFirstWrongAttemptByOccurenceTopFive = _participantFirstWrongAttemptByOccurence.OrderByDescending(m => m.Value).Take(ScaleRange).ToDictionary(x => x.Key, x => x.Value);
        }

        public ICollection<int>? Data
        {
            get
            {
                if (_participantFirstWrongAttemptByOccurenceTopFive != null && _participantNum == null)
                {
                    _participantNum = _participantFirstWrongAttemptByOccurenceTopFive.Values.ToList();
                }
                return _participantNum;
            }
            set
            {
                if (value != null && _participantNum == null)
                {
                    _participantNum = value;
                }
            }
        }

        public ICollection<string>? Labels
        {
            get
            {
                if (_scoreList == null && _participantFirstWrongAttemptByOccurenceTopFive != null)
                {
                    _scoreList = _participantFirstWrongAttemptByOccurenceTopFive.Keys.ToList();
                }
                return _scoreList;
            }
            set
            {
                if (value != null && _scoreList == null)
                {
                    _scoreList = value;
                }
            }
        }
    }

    public class TotalNumOfAttempts
    {
        private ICollection<int>? _numAttemptList;
        private ICollection<int>? _participantNum;

        private IEnumerable<IGrouping<int, int>>? _participantNumOfAttemptsByOccurence;

        public TotalNumOfAttempts(IEnumerable<IGrouping<int, int>> participantNumOfAttemptsByOccurence)
        {
            _participantNumOfAttemptsByOccurence = participantNumOfAttemptsByOccurence ?? throw new ArgumentNullException(nameof(participantNumOfAttemptsByOccurence));
        }

        public ICollection<int>? Data
        {
            get
            {
                if (_participantNumOfAttemptsByOccurence != null && _participantNum == null)
                {
                    _participantNum = _participantNumOfAttemptsByOccurence.Select(x => x.Count()).ToList();
                }
                return _participantNum;
            }
            set
            {
                if (value != null && _participantNum == null)
                {
                    _participantNum = value;
                }
            }
        }

        public ICollection<int>? Labels
        {
            get
            {
                if (_numAttemptList == null && _participantNumOfAttemptsByOccurence != null)
                {
                    _numAttemptList = _participantNumOfAttemptsByOccurence.Select(x => x.Key).ToList();
                }
                return _numAttemptList;
            }
            set
            {
                if (value != null && _numAttemptList == null)
                {
                    _numAttemptList = value;
                }
            }
        }
    }

    public class SelectorResult
    {
        private ICollection<decimal>? _scoreList;
        private ICollection<int>? _participantNum;
        private int _correct, _wrong;

        private const string correctLabel = "Correct";
        private const string wrongLabel = "Wrong";

        public SelectorResult(int correct, int wrong)
        {
            _correct = correct;
            _wrong = wrong;
        }

        public ICollection<int>? Data
        {
            get => new[] { _correct, _wrong };
        }

        public ICollection<string>? Labels
        {
            get => new[] { correctLabel, wrongLabel };
        }
    }

    public enum DNDBucketSerial
    {
        First = 1,
        Second = 2,
        Third = 3,
        Fourth = 4
    }
}

