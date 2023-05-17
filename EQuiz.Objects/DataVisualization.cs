using System;
using System.Text.Json.Serialization;

namespace EQuiz.Objects
{
    public class ScoreChart
    {
        private int _precision;
        private ICollection<decimal>? _scoreList;
        private ICollection<int>? _participantNum;
        private IEnumerable<IGrouping<decimal, decimal>>? _participantScoreByOccurence;
        private List<object> _scoresRange = new List<object>();

        private List<decimal> _labels = new List<decimal>();

        public ScoreChart(IEnumerable<IGrouping<decimal, decimal>> participantScoreByOccurence)
        {
            _participantScoreByOccurence = participantScoreByOccurence ?? throw new ArgumentNullException(nameof(participantScoreByOccurence));
            var minScore = participantScoreByOccurence.ToList().Min(x => x.Key);
            var maxScore = participantScoreByOccurence.ToList().Max(x => x.Key);
            _precision = Math.Min(ChartData.GetDecimalNumbersCount(minScore), 2);

            bool isDecimal = ChartData.HasFractionalPart(minScore);

            if (!isDecimal)
            {
                _scoresRange = ChartData.GenerateValuesBetween(Convert.ToInt16(minScore), Convert.ToInt16(maxScore));
            }
            else
            {
                _scoresRange = ChartData.GenerateValuesBetween(Convert.ToDecimal(minScore), Convert.ToDecimal(maxScore));
            }

        }

        public ICollection<object>? Data
        {
            get
            {
                return _scoresRange;
            }
            set
            {
                if (value != null && _scoresRange == null)
                {
                    _scoresRange = value.ToList();
                }
            }
        }

        public ICollection<decimal>? Labels
        {
            get
            {
                //if (_scoresRange.Count > 0)
                //{
                _labels.Clear();
                    for (int i = 0; i < _scoresRange.Count; i++)
                    {
                        var data = Convert.ToDecimal(_scoresRange[i]);
                        var items = _participantScoreByOccurence?.Where(x => Math.Round(x.Key, _precision) == data)?.ToList();
                        var count = items?.Count > 0 ? items[0].Count() : 0;
                        _labels.Add(count);
                    }
                //}
                return _labels;
            }
            set
            {
                if (value != null && _scoresRange == null)
                {
                    _labels = value.ToList();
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

        private List<object> _attemptsRange = new List<object>();

        private List<decimal> _labels = new List<decimal>();

        private IEnumerable<IGrouping<int, int>>? _participantNumOfAttemptsByOccurence;

        public TotalNumOfAttempts(IEnumerable<IGrouping<int, int>> participantNumOfAttemptsByOccurence)
        {
            _participantNumOfAttemptsByOccurence = participantNumOfAttemptsByOccurence ?? throw new ArgumentNullException(nameof(participantNumOfAttemptsByOccurence));

            var minScore = participantNumOfAttemptsByOccurence.ToList().Min(x => x.Key);
            var maxScore = participantNumOfAttemptsByOccurence.ToList().Max(x => x.Key);
            bool isDecimal = ChartData.HasFractionalPart(minScore);

            if (!isDecimal)
            {
                _attemptsRange = ChartData.GenerateValuesBetween(Convert.ToInt16(minScore), Convert.ToInt16(maxScore));
            }
            else
            {
                _attemptsRange = ChartData.GenerateValuesBetween(Convert.ToDecimal(minScore), Convert.ToDecimal(maxScore));
            }
        }

        public ICollection<object>? Data
        {
            get
            {
                return _attemptsRange;
            }
            set
            {
                if (value != null && _attemptsRange == null)
                {
                    _attemptsRange = value.ToList();
                }
            }
        }

        public ICollection<decimal>? Labels
        {
            get
            {
                if (_attemptsRange.Count > 0)
                {
                    _labels.Clear();
                    for (int i = 0; i < _attemptsRange.Count; i++)
                    {
                        var data = Convert.ToInt16(_attemptsRange[i]);
                        var items = _participantNumOfAttemptsByOccurence?.Where(x => x.Key == data)?.ToList();
                        var count = items?.Count > 0 ? items[0].Count() : 0;
                        _labels.Add(count);
                    }
                }
                return _labels;
            }
            set
            {
                if (value != null && _attemptsRange == null)
                {
                    _labels = value.ToList();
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

    public class ChartData
    {
        public static List<object> GenerateValuesBetween(int start, int end)
        {
            List<object> values = new List<object>();
            values.Add(start);
            // Iterate through the range of values between start and end
            for (int i = start + 1; i < end; i++)
            {
                values.Add(i);
            }

            if (start != end)
            {
                values.Add(end);
            }

            return values;
        }

        public static List<object> GenerateValuesBetween(decimal start, decimal end)
        {
            int precision = 1;
            List<object> values = new List<object>();
            var count = GetDecimalNumbersCount(start);

            // Calculate the step value to generate values between start and end
            decimal step = 0.1m;
            if (count > 1)
            {
                precision = 2;
                step = 0.01m;
            }
            start = Math.Round(start, precision);
            end = Math.Round(end, precision);

            values.Add(start);
            // Iterate through the range of values between start and end
            decimal currentValue = start + step;
            while (currentValue < end)
            {
                values.Add(currentValue);
                currentValue += step;
            }
            if (start != end)
            {
                values.Add(end);
            }
            return values;
        }

        public static int GetDecimalNumbersCount(decimal number)
        {
            // Convert the decimal number to string
            string numberString = number.ToString();

            // Find the position of the decimal point
            int decimalPointIndex = numberString.IndexOf('.');

            // If decimal point exists, return the count of numbers after it
            if (decimalPointIndex >= 0)
            {
                return numberString.Length - decimalPointIndex - 1;
            }
            else
            {
                // If no decimal point, return 0
                return 0;
            }
        }

        public static bool HasFractionalPart(decimal number)
        {
            return (number % 1) != 0;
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

