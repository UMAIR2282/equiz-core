using EQuiz.Objects;
using EQuiz.BAL.Utils;
using System.Collections.Generic;
using System.Net.Sockets;

namespace EQuiz.BAL.Services;

public class ResultsService
{
    public static async Task<VisualizationResultsDto> GetVisualizationResults(TestsService _testsService, string token)
    {
        var lstTest = await _testsService.GetAsyncAllByToken(token);
        var index = 0;

        foreach (var test in lstTest)
        {
            if (test != null && test?.isFinished == false && test?.additionalDetails?.deadline?.dateTime <= DateTime.Now)
            {
                lstTest[index] = CommonFunctions.CalculateFinalScore(test, test);
                lstTest[index].isFinished = true;
                var testID = await _testsService.UpsertUserTestAsync(lstTest[index]);
            }
            index++;
        }

        var inprogressTestsList = lstTest.Where(x => x.isFinished == false).ToList();
        var finishedTestsList = lstTest.Where(x => x.isFinished == true).ToList();

        List<UserTestViewModel> lstUserTestViewModel = new List<UserTestViewModel>();
        List<UserTestQuestion> userTestQuestions = new List<UserTestQuestion>();

        foreach (var item in finishedTestsList)
        {
            UserTestViewModel userTestViewModel = new UserTestViewModel();

            userTestViewModel.TotalScoregained = Convert.ToDecimal(item.questions.Where(x => x.hasAnswered == true).Sum(x => x.gainScore));
            userTestViewModel.AvergaeTimeSpent = (decimal)(item.finishedOn != null ? item.finishedOn.Value.Subtract(item.lastModifiedDate.Value).TotalSeconds : 0);
            userTestQuestions.AddRange(item.questions.Where(x => x.hasAnswered == true));
            userTestViewModel.userTest = item;
            lstUserTestViewModel.Add(userTestViewModel);
        }

        var maxScore = lstUserTestViewModel != null && lstUserTestViewModel.Count > 0 ? lstUserTestViewModel.MaxBy(i => i.TotalScoregained).TotalScoregained : 0;



        var newLstQuestions = userTestQuestions.GroupBy(t => new { Title = t.promptEn, seqId = t.sequenceId, interfaceTag = t.interfaceTag })
            .Select(g => new
            {
                AverageScore = g.Average(p => p.gainScore),
                Title = g.Key.Title,
                seqId = g.Key.seqId,
            }).OrderBy(x => x.seqId).ToList();

        var questionGroups = userTestQuestions.GroupBy(x => new { x.sequenceId, interfaceTag = x.interfaceTag }).ToList();

        var questions = new List<dynamic>();

        foreach (var item in questionGroups)
        {
            var currentQuestions = userTestQuestions.Where(x => x.sequenceId == item.Key.sequenceId && x.interfaceTag == item.Key.interfaceTag).ToList();

            var qmaxScore = currentQuestions != null && currentQuestions.Count > 0 ? currentQuestions.MaxBy(i => i.gainScore).gainScore : 0;
            var qaverageScore = currentQuestions != null && currentQuestions.Count > 0 ? currentQuestions.Average(x => x.gainScore) : 0;

            var selectorCorrect = currentQuestions.Where(x => x.interfaceTag == InterfaceTags.Selector).GroupBy(n => n.isCorrect)
                     .Select(n => new
                     {
                         isCorrect = n.Key,
                         Count = n.Count()
                     }).ToList();

            dynamic selectorCorrectLabels = new List<dynamic>();
            selectorCorrectLabels.Add("Correct");
            selectorCorrectLabels.Add("Wrong");

            dynamic selectorCorrectData = new List<dynamic>();
            var correctCount = selectorCorrect.Where(x => x.isCorrect == true).Select(x => x.Count).FirstOrDefault();
            var wrongCount = selectorCorrect.Where(x => x.isCorrect == false).Select(x => x.Count).FirstOrDefault();
            selectorCorrectData.Add(correctCount);
            selectorCorrectData.Add(wrongCount);

            var totalAttempst = currentQuestions.GroupBy(n => new { n.interfaceTag, totalNoOfAttempts = n.totalNoOfAttempts })
                         .Select(n => new
                         {
                             interfaceTag = n.Key,
                             totalNoOfAttempts = n.Key.totalNoOfAttempts,
                             Count = n.Count()
                         }).ToList();


            Dictionary<string, int> commonMistakes = new Dictionary<string, int>();


            var selectorCommonMistakes = currentQuestions.Where(x => x.isCorrect == false && x.interfaceTag == InterfaceTags.Selector).GroupBy(n => new { n.interfaceTag, answer = n.answer })
                         .Select(n => new
                         {
                             interfaceTag = n.Key,
                             label = n.Key.answer,
                             Count = n.Count()
                         }).ToList();

            foreach (var cques in selectorCommonMistakes)
            {
                commonMistakes.Add(cques.label, cques.Count);
            }

            var rhymificationQuestions = currentQuestions.Where(x => x.interfaceTag == InterfaceTags.Rhymification).ToList();

            foreach (var rhym in rhymificationQuestions)
            {
                if (rhym.pairs != null && rhym.pairs.Count > 0 && rhym.answers != null && rhym.answers.Count > 0)
                {
                    Dictionary<string, int> pairMistakes = new Dictionary<string, int>();
                    foreach (var pair in rhym.pairs)
                    {
                        var givenanswer = rhym.answers.Where(x => x.randomizedSequenceId == pair.sequenceId).FirstOrDefault();
                        if (givenanswer != null && pair.isRhymed != CommonFunctions.GetBool(givenanswer.chosenAnswer.ToLower()))
                        {
                            pairMistakes.Add(givenanswer.chosenAnswer.ToLower(), 1);
                        }
                    }
                    var rhymificationCommonMistakes = pairMistakes.GroupBy(n => new { n.Key })
                         .Select(n => new
                         {
                             label = n.Key,
                             Count = n.Count()
                         }).ToList();
                    foreach (var rm in rhymificationCommonMistakes)
                    {
                        commonMistakes.Add(rm.label.ToString(), rm.Count);
                    }
                }
            }

            var gamificationQuestions = currentQuestions.Where(x => x.interfaceTag == InterfaceTags.Gamification).ToList();
            foreach (var gamification in gamificationQuestions)
            {
                if (gamification.attemptedChoices != null && gamification.attemptedChoices.Count > 0)
                {
                    var dopplerCommonMistakes = gamification.attemptedChoices.GroupBy(n => new { n.item })
                         .Select(n => new
                         {
                             label = n.Key,
                             Count = n.Count()
                         }).ToList();
                    foreach (var gm in dopplerCommonMistakes)
                    {
                        commonMistakes.Add(gm.label.ToString(), gm.Count);
                    }
                }
            }

            var dopplerQuestions = currentQuestions.Where(x => x.interfaceTag == InterfaceTags.Doppler).ToList();
            foreach (var doppler in dopplerQuestions)
            {
                if (doppler.incorrectTagsDNDPlain != null && doppler.incorrectTagsDNDPlain.Count > 0)
                {
                    var dopplerCommonMistakes = doppler.incorrectTagsDNDPlain.GroupBy(n => new { n.randomizedSequenceId })
                         .Select(n => new
                         {
                             label = n.Key,
                             Count = n.Count()
                         }).ToList();
                    foreach (var dm in dopplerCommonMistakes)
                    {
                        commonMistakes.Add(dm.label.ToString(), dm.Count);
                    }
                }
            }

            var bucketsQuestions = currentQuestions.Where(x => x.interfaceTag == InterfaceTags.Buckets).ToList();
            foreach (var bucket in bucketsQuestions)
            {
                if (bucket.incorrectTagsDNDBucket != null && bucket.incorrectTagsDNDBucket.Count > 0)
                {
                    var bucketsCommonMistakes = bucket.incorrectTagsDNDBucket.GroupBy(n => new { n.bucketNumber })
                         .Select(n => new
                         {
                             label = n.Key,
                             Count = n.Count()
                         }).ToList();
                    foreach (var bm in bucketsCommonMistakes)
                    {
                        commonMistakes.Add(bm.label.ToString(), bm.Count);
                    }
                }
            }

            var topFiveMistakes = commonMistakes != null && commonMistakes.Count > 0 ? commonMistakes.OrderByDescending(m => m.Value).Take(5).ToDictionary(m => m.Key, m => m.Value) : new Dictionary<string, int>();

            string[] commonMistakeLabels = topFiveMistakes != null && topFiveMistakes.Count > 0 ? topFiveMistakes.Keys.ToArray() : null;
            int[] commonMistakeData = topFiveMistakes != null && topFiveMistakes.Count > 0 ? topFiveMistakes.Values.ToArray() : null;

            var fristWrongAttempst = currentQuestions.Where(x => x.isCorrect == false && !string.IsNullOrWhiteSpace(x.firstWrongAttempt)).GroupBy(n => new { n.interfaceTag, firstWrongAttempt = n.firstWrongAttempt, answer = n.answer })
                         .Select(n => new
                         {
                             interfaceTag = n.Key,
                             answer = n.Key.answer,
                             firstWrongAttempt = n.Key.firstWrongAttempt,
                             Count = n.Count()
                         }).ToList();

            var wrongAttemptsTitles = fristWrongAttempst.Select(x => x.firstWrongAttempt).ToArray();
            var wrongAttemptsScores = fristWrongAttempst.Select(x => x.Count).ToArray();

            var lstMaxScoreGained = currentQuestions.GroupBy(t => new { Title = t.promptEn, interfaceTag = t.interfaceTag }, (key, g) => g.OrderByDescending(y => y.gainScore).First()).OrderBy(x => x.sequenceId).ToList();

            List<int> lstqno = new List<int>();
            List<int> chartQuesRanges = new List<int>();
            foreach (var questi in lstMaxScoreGained)
            {
                var questions1 = currentQuestions.Where(x => x.sequenceId == questi.sequenceId && x.Id == questi.Id).ToList();

                var groups = questions.GroupBy(n => new { n.answer, interfaceTag = n.interfaceTag })
                         .Select(n => new
                         {
                             MetricName = n.Key,
                             MetricCount = n.Count()
                         })
                         .OrderBy(n => n.MetricName);
                lstqno = new List<int>();

                for (int i = 0; i < 50; i = i + 5)
                {
                    lstqno.Add(i);
                }


                chartQuesRanges = new List<int>();

                for (int i = 0; i < lstqno.Count; i++)
                {
                    var data = lstqno[i];
                    var scoreCount = questions1.Where(x => x.gainScore >= data && x.gainScore <= (data + 4)).ToList().Count;
                    chartQuesRanges.Add(scoreCount);
                }
            }

            List<int> totalNoOfAttempts = new List<int>();

            for (int i = 0; i < lstqno.Count; i++)
            {
                var data = lstqno[i];
                var scoreCount = totalAttempst.Where(x => x.totalNoOfAttempts >= data && x.totalNoOfAttempts <= (data + 4)).ToList().Count;
                totalNoOfAttempts.Add(scoreCount);
            }


            dynamic question = new
            {
                score = qmaxScore,
                averageScore = qaverageScore,
                scoreChart = new
                {
                    labels = new[] { lstqno },
                    data = new[] { chartQuesRanges }
                },
                commonMistakes = new
                {
                    label = commonMistakeLabels,
                    data = commonMistakeData,
                },
                totalNumOfAttempts = new
                {
                    label = new[] { lstqno },
                    data = new[] { totalNoOfAttempts },
                },
                firstWrongAttempt = new
                {
                    label = new[] { wrongAttemptsTitles },
                    data = new[] { wrongAttemptsScores },
                },
                selectorResult = new
                {
                    label = new[] { selectorCorrectLabels },
                    data = new[] { selectorCorrectData },
                },
                firstBucketCommonMistakes = new
                {
                    label = new[] { "" },
                    data = new[] { "" },
                },
                secondBucketCommonMistakes = new
                {
                    label = new[] { "" },
                    data = new[] { "" },
                },
                thirdBucketCommonMistakes = new
                {
                    label = new[] { "" },
                    data = new[] { "" },
                },
                fourthBucketCommonMistakes = new
                {
                    label = new[] { "" },
                    data = new[] { "" },
                },
                firstBucketFirstWrongAttempt = new
                {
                    label = new[] { "" },
                    data = "    ",
                },
                secondBucketFirstWrongAttempt = new
                {
                    label = new[] { "" },
                    data = new[] { "" },
                },
                thirdBucketFirstWrongAttempt = new
                {
                    label = new[] { "" },
                    data = new[] { "" },
                },
                fourthBucketFirstWrongAttempt = new
                {
                    label = new[] { "" },
                    data = new[] { "" },
                },
                firstBucketTotalNumOfAttempts = new
                {
                    label = new[] { "" },
                    data = new[] { "" },
                },
                secondBucketTotalNumOfAttempts = new
                {
                    label = new[] { "" },
                    data = new[] { "" },
                },
                thirdBucketTotalNumOfAttempts = new
                {
                    label = new[] { "" },
                    data = new[] { "" },
                },
                fourthBucketTotalNumOfAttempts = new
                {
                    label = new[] { "" },
                    data = new[] { "" },
                },
            };
            questions.Add(question);
        }

        var quesTitles = newLstQuestions.Select(x => x.Title).ToArray();
        var quesScores = newLstQuestions.Select(x => x.AverageScore).ToArray();

        var averageScore = lstUserTestViewModel != null && lstUserTestViewModel.Count > 0 ? lstUserTestViewModel.Average(x => x.TotalScoregained) : 0;
        var averageTime = lstUserTestViewModel != null && lstUserTestViewModel.Count > 0 ? lstUserTestViewModel.Average(x => x.AvergaeTimeSpent) : 0;

        List<int> lstno = new List<int>();
        for (int i = 0; i < maxScore; i = i + 10)
        {
            lstno.Add(i);
        }
        lstno.Add(Convert.ToInt32(maxScore));

        List<int> chartRanges = new List<int>();

        for (int i = 0; i < lstno.Count; i++)
        {
            var data = lstno[i];
            var scoreCount = lstUserTestViewModel.Where(x => x.TotalScoregained >= data && x.TotalScoregained <= (data + 9)).ToList().Count;
            chartRanges.Add(scoreCount);
        }

        OverallPerformance overallPerformance = new OverallPerformance
        {
            maxScore = maxScore,
            averageScore = averageScore,
            averageTime = averageTime,
            averageScoreByQuestion = new List<AverageScoreByQuestion> {
                new AverageScoreByQuestion {
                    labels = quesTitles,
                    data = quesScores
                }
            },
            totalScore = new List<TotalScore> {
                new TotalScore {
                    labels = lstno,
                    data = chartRanges
                }
            }
        };

        var CompSubmissionsCount = await _testsService.GetCompSubmissionsCount(token);
        var InprogressSubmissionsCount = await _testsService.GetInprogressSubmissionsCount(token);

        Submission submission = new Submission
        {
            completed = CompSubmissionsCount,
            inProgress = InprogressSubmissionsCount
        };

        var testName = lstTest != null && lstTest?.Count > 0 ? lstTest[0]?.name : string.Empty;
        return new VisualizationResultsDto
        {
            Submission = submission,
            TestName = testName,
            OverallPerformance = overallPerformance,
            Questions = questions
        };
    }
}
