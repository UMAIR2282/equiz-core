using System;
using EQuiz.Objects;

namespace EQuiz.BAL.Services
{
    public class AggregationService
    {
        private int _totalNumOfFinishedResponse = 0;
        private int _totalTimeOfResponses = 0;
        private decimal _testAverageScore = 0.0M;
        private decimal _testMaxPossibleScore = 0.0M;
        private List<decimal> _participantsScore = new List<decimal> { };
        private TestDataVisualization? _testDataVisualization;

        private Dictionary<int, decimal> _totalScoreByRandomizedSequenceId = new Dictionary<int, decimal>();
        private Dictionary<InterfaceTags, Dictionary<int, IEnumerable<UserTestQuestion>>> _questionsByInterfaceTagsAndRandomizedSequenceId = new Dictionary<InterfaceTags, Dictionary<int, IEnumerable<UserTestQuestion>>>();

        public void AggregateOverAllPerformance(IList<UserTest> responses)
        {
            if (responses == null || responses.Count == 0) return;

            _testMaxPossibleScore = responses.FirstOrDefault()?.questions.ToList().Sum(x => x.score) ?? 0.0M;
            responses.ToList().ForEach(response =>
            {
                if (response.isFinished == false) return;
                _totalNumOfFinishedResponse++;
                _totalTimeOfResponses += (int)(response.finishedOn != null ? response.finishedOn.Value.Subtract(response.createdDate.Value).TotalSeconds : 0);
                FormulateQuestionCategories(response);
            });

            _testDataVisualization = new TestDataVisualization
            {
                Submission = new Submission
                {
                    completed = _totalNumOfFinishedResponse,
                    inProgress = responses.Count - _totalNumOfFinishedResponse
                },
            };

            if (_totalNumOfFinishedResponse > 0)
            {
                _testAverageScore = _totalScoreByRandomizedSequenceId.Sum(x => x.Value) / _totalNumOfFinishedResponse;
                _testDataVisualization.OverallPerformance = new OverallPerformance
                {
                    averageScore = _testAverageScore,
                    averageTime = _totalTimeOfResponses / responses.Count,
                    maxScore = _testMaxPossibleScore,
                    averageScoreByQuestion = new AverageScoreByQuestion { TotalScoreByRandomizedSequenceId = _totalScoreByRandomizedSequenceId, TotalNumOfFinishedResponses = _totalNumOfFinishedResponse },
                    totalScore = new ScoreChart(_participantsScore.GroupBy(i => i))
                    //totalScore = new TotalScore { ParticipantScoreByOccurence = _participantsScore.GroupBy(i => i) }
                };
            }
        }

        private void FormulateQuestionCategories(UserTest response)
        {
            var participantResponseScore = 0.0M;
            response.questions.ToList().ForEach(questionResponse =>
            {
                if (_questionsByInterfaceTagsAndRandomizedSequenceId.ContainsKey(questionResponse.interfaceTag))
                {
                    if (_questionsByInterfaceTagsAndRandomizedSequenceId[questionResponse.interfaceTag].ContainsKey((int)questionResponse.sequenceId))
                    {
                        _questionsByInterfaceTagsAndRandomizedSequenceId
                                    [questionResponse.interfaceTag]
                                    [(int)questionResponse.sequenceId] = _questionsByInterfaceTagsAndRandomizedSequenceId
                                    [questionResponse.interfaceTag]
                                    [(int)questionResponse.sequenceId].Concat(new[] { questionResponse });
                    }
                    else
                    {
                        InitializeListByInterfaceTagAndInsertResponse(questionResponse);
                    }
                }
                else
                {
                    _questionsByInterfaceTagsAndRandomizedSequenceId[questionResponse.interfaceTag] = new Dictionary<int, IEnumerable<UserTestQuestion>>();
                    InitializeListByInterfaceTagAndInsertResponse(questionResponse);
                }

                if (!_totalScoreByRandomizedSequenceId.ContainsKey((int)questionResponse.sequenceId))
                {
                    _totalScoreByRandomizedSequenceId[(int)questionResponse.sequenceId] = 0.0M;
                }
                participantResponseScore += questionResponse.gainScore.GetValueOrDefault();
                _totalScoreByRandomizedSequenceId[(int)questionResponse.sequenceId] += questionResponse.gainScore.GetValueOrDefault();
            });
            _participantsScore.Add(participantResponseScore);
        }


        private void InitializeListByInterfaceTagAndInsertResponse(UserTestQuestion questionResponse)
        {
            _questionsByInterfaceTagsAndRandomizedSequenceId
                        [questionResponse.interfaceTag]
                        [(int)questionResponse.sequenceId] = new List<UserTestQuestion>() { questionResponse };
        }

        public async Task<TestDataVisualization?> AggregateQuestions(Test test)
        {
            if (_testDataVisualization == null) return null;
            _testDataVisualization.QuestionAnalyzers = new List<BaseAnalyzer>();

            var tasks = new List<Task>();

            foreach (KeyValuePair<InterfaceTags, Dictionary<int, IEnumerable<UserTestQuestion>>> entry in _questionsByInterfaceTagsAndRandomizedSequenceId)
            {
                switch (entry.Key)
                {
                    case InterfaceTags.Gamification:
                        foreach (KeyValuePair<int, IEnumerable<UserTestQuestion>> entry2 in _questionsByInterfaceTagsAndRandomizedSequenceId[entry.Key])
                        {
                            var Analyzer = new GamificationAnalyzer(_questionsByInterfaceTagsAndRandomizedSequenceId[entry.Key][entry2.Key].ToList(), test);
                            _testDataVisualization.QuestionAnalyzers.Add(Analyzer);
                            tasks.Add(Analyzer.Analyze());
                        }
                        break;
                    case InterfaceTags.Selector:
                        foreach (KeyValuePair<int, IEnumerable<UserTestQuestion>> entry2 in _questionsByInterfaceTagsAndRandomizedSequenceId[entry.Key])
                        {
                            var Analyzer = new SelectorAnalyzer(_questionsByInterfaceTagsAndRandomizedSequenceId[entry.Key][entry2.Key].ToList(), test);
                            _testDataVisualization.QuestionAnalyzers.Add(Analyzer);
                            tasks.Add(Analyzer.Analyze());
                        }
                        break;
                    case InterfaceTags.Doppler:
                        foreach (KeyValuePair<int, IEnumerable<UserTestQuestion>> entry2 in _questionsByInterfaceTagsAndRandomizedSequenceId[entry.Key])
                        {
                            var Analyzer = new DopplerAnalyzer(_questionsByInterfaceTagsAndRandomizedSequenceId[entry.Key][entry2.Key].ToList(), test);
                            _testDataVisualization.QuestionAnalyzers.Add(Analyzer);
                            tasks.Add(Analyzer.Analyze());
                        }
                        break;
                    case InterfaceTags.Buckets:
                        foreach (KeyValuePair<int, IEnumerable<UserTestQuestion>> entry2 in _questionsByInterfaceTagsAndRandomizedSequenceId[entry.Key])
                        {
                            var Analyzer = new BucketsAnalyzer(_questionsByInterfaceTagsAndRandomizedSequenceId[entry.Key][entry2.Key].ToList(), test);
                            _testDataVisualization.QuestionAnalyzers.Add(Analyzer);
                            tasks.Add(Analyzer.Analyze());
                        }
                        break;
                }
            }

            await Task.WhenAll(tasks);
            _testDataVisualization.QuestionAnalyzers = _testDataVisualization.QuestionAnalyzers.OrderBy(qAnalyzer => qAnalyzer.SequenceId).ToList();
            return _testDataVisualization;
        }
    }
}
