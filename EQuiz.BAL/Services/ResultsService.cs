using EQuiz.Objects;
using EQuiz.BAL.Utils;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Collections;
using System.Reflection.Emit;

namespace EQuiz.BAL.Services;

public class ResultsService
{
    public static async Task<VisualizationResultsDto> GetVisualizationResults(TestsService _testsService, string token)
    {
        var lstTest = await _testsService.GetAsyncAllByToken(token);
        var index = 0;

        foreach (var test in lstTest)
        {
            if (test != null && test?.isFinished == false && test?.additionalDetails?.deadline?.dateTime != null && test?.additionalDetails?.deadline?.dateTime <= DateTime.Now)
            {
                test.questions = CommonFunctions.QuestionsForceSubmission(test.questions);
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

            item.questions.ToList().ForEach(b => b.participantId = item.UserId);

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

            /*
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
            */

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

            if (item.Key.interfaceTag == InterfaceTags.Selector)
            {
                dynamic questionFields = new
                {
                    score = qmaxScore,
                    averageScore = qaverageScore,
                    commonMistakes = new
                    {
                        label = commonMistakeLabels,
                        data = commonMistakeData,
                    },
                    selectorResult = new
                    {
                        label = new[] { selectorCorrectLabels },
                        data = new[] { selectorCorrectData },
                    }
                };
                questions.Add(questionFields);
            }
            else if (item.Key.interfaceTag == InterfaceTags.Gamification)
            {
                dynamic questionFields = new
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
                    }
                };
                questions.Add(questionFields);
            }
            else if (item.Key.interfaceTag == InterfaceTags.Rhymification)
            {
                dynamic questionFields = new
                {
                    score = qmaxScore,
                    averageScore = qaverageScore,
                    scoreChart = new
                    {
                        labels = new[] { lstqno },
                        data = new[] { chartQuesRanges }
                    }
                };
                questions.Add(questionFields);
            }
            else if (item.Key.interfaceTag == InterfaceTags.Doppler)
            {
                dynamic questionFields = new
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
                    }
                };
                questions.Add(questionFields);
            }
            else if (item.Key.interfaceTag == InterfaceTags.Buckets)
            {
                List<incorrectTagsDNDBucket> incorrectTagsDNDBuckets = new List<incorrectTagsDNDBucket>();
                List<FirstHeaderItem> firstHeaderItems = new List<FirstHeaderItem>();
                List<SecondHeaderItem> secondHeaderItems = new List<SecondHeaderItem>();
                List<ThirdHeaderItem> thirdHeaderItems = new List<ThirdHeaderItem>();
                List<FourthHeaderItem> fourthHeaderItems = new List<FourthHeaderItem>();

                foreach (var bucketQuestion in currentQuestions)
                {
                    if (bucketQuestion.incorrectTagsDNDBucket != null && bucketQuestion.incorrectTagsDNDBucket.Count > 0)
                    {
                        bucketQuestion.incorrectTagsDNDBucket.ToList().ForEach(b => b.participantId = bucketQuestion.participantId);
                        bucketQuestion.incorrectTagsDNDBucket.ToList().ForEach(b => b.questionId = bucketQuestion.Id);
                        incorrectTagsDNDBuckets.AddRange(bucketQuestion.incorrectTagsDNDBucket);
                    }

                    if (bucketQuestion.firstHeaderItems != null && bucketQuestion.firstHeaderItems.Count > 0)
                    {
                        bucketQuestion.firstHeaderItems.ToList().ForEach(b => b.participantId = bucketQuestion.participantId);
                        bucketQuestion.firstHeaderItems.ToList().ForEach(b => b.questionId = bucketQuestion.Id);
                        firstHeaderItems.AddRange(bucketQuestion.firstHeaderItems);
                    }

                    if (bucketQuestion.secondHeaderItems != null && bucketQuestion.secondHeaderItems.Count > 0)
                    {
                        bucketQuestion.secondHeaderItems.ToList().ForEach(b => b.participantId = bucketQuestion.participantId);
                        bucketQuestion.secondHeaderItems.ToList().ForEach(b => b.questionId = bucketQuestion.Id);
                        secondHeaderItems.AddRange(bucketQuestion.secondHeaderItems);
                    }

                    if (bucketQuestion.thirdHeaderItems != null && bucketQuestion.thirdHeaderItems.Count > 0)
                    {
                        bucketQuestion.thirdHeaderItems.ToList().ForEach(b => b.participantId = bucketQuestion.participantId);
                        bucketQuestion.thirdHeaderItems.ToList().ForEach(b => b.questionId = bucketQuestion.Id);
                        thirdHeaderItems.AddRange(bucketQuestion.thirdHeaderItems);
                    }

                    if (bucketQuestion.fourthHeaderItems != null && bucketQuestion.fourthHeaderItems.Count > 0)
                    {
                        bucketQuestion.fourthHeaderItems.ToList().ForEach(b => b.participantId = bucketQuestion.participantId);
                        bucketQuestion.fourthHeaderItems.ToList().ForEach(b => b.questionId = bucketQuestion.Id);
                        fourthHeaderItems.AddRange(bucketQuestion.fourthHeaderItems);
                    }
                }

                Dictionary<string, int> firstBucketMistakes = new Dictionary<string, int>();
                Dictionary<string, int> secondBucketMistakes = new Dictionary<string, int>();
                Dictionary<string, int> thirdBucketMistakes = new Dictionary<string, int>();
                Dictionary<string, int> fourthBucketMistakes = new Dictionary<string, int>();


                Dictionary<string, int> firstBucketFirstMistakes = new Dictionary<string, int>();
                Dictionary<string, int> secondBucketFirstMistakes = new Dictionary<string, int>();
                Dictionary<string, int> thirdBucketFirstMistakes = new Dictionary<string, int>();
                Dictionary<string, int> fourthBucketFirstMistakes = new Dictionary<string, int>();

                Dictionary<string, int> firstBucketTotalAttempts = new Dictionary<string, int>();
                Dictionary<string, int> secondBucketTotalAttempts = new Dictionary<string, int>();
                Dictionary<string, int> thirdBucketTotalAttempts = new Dictionary<string, int>();
                Dictionary<string, int> fourthBucketTotalAttempts = new Dictionary<string, int>();

                #region First Bucket Attempts

                var firstHeaderItem = firstHeaderItems.GroupBy(n => new { questionId = n.questionId, participantId = n.participantId })
                            .Select(n => new
                            {
                                label = n.Key.participantId,
                                quesion = n.Key.questionId,
                                Count = n.Count()
                            }).OrderByDescending(x => x.Count).ToList();


                var firstBucketCounts = incorrectTagsDNDBuckets.Where(x => x.bucketNumber == 1).GroupBy(n => new { questionId = n.questionId, participantId = n.participantId })
                        .Select(n => new
                        {
                            label = n.Key.participantId,
                            quesion = n.Key.questionId,
                            Count = n.Count()
                        }).OrderByDescending(x => x.Count).ToList();

                var firstTotalAttempats = firstBucketCounts;
                if ((firstTotalAttempats == null || firstTotalAttempats.Count == 0) && (firstHeaderItem != null && firstHeaderItem.Count > 0))
                {
                    firstTotalAttempats = firstHeaderItem;
                }
                else if (firstTotalAttempats != null && firstTotalAttempats.Count > 0 && (firstHeaderItem != null && firstHeaderItem.Count > 0))
                {
                    firstTotalAttempats = (from fh in firstHeaderItem
                                           join fb in firstBucketCounts
                                            on new { fh.label, fh.quesion } equals new { fb.label, fb.quesion }
                                           select new { label = fb.label, quesion = fb.quesion, Count = (fb.Count + fh.Count) })
                               .ToList();
                }

                var firstBucketsAttempts = firstTotalAttempats.GroupBy(n => new { n.Count })
                        .Select(n => new
                        {
                            label = n.Key.Count,
                            Count = n.Count()
                        }).OrderByDescending(x => x.Count).Take(5).ToList();

                foreach (var bucket in firstBucketsAttempts)
                {
                    firstBucketTotalAttempts.Add(bucket.label.ToString(), bucket.Count);
                }
                #endregion First Bucket Attempts

                #region Second Bucket Attempts

                var secondHeaderItem = secondHeaderItems.GroupBy(n => new { questionId = n.questionId, participantId = n.participantId })
                            .Select(n => new
                            {
                                label = n.Key.participantId,
                                quesion = n.Key.questionId,
                                Count = n.Count()
                            }).OrderByDescending(x => x.Count).ToList();


                var secondBucketCounts = incorrectTagsDNDBuckets.Where(x => x.bucketNumber == 2).GroupBy(n => new { questionId = n.questionId, participantId = n.participantId })
                        .Select(n => new
                        {
                            label = n.Key.participantId,
                            quesion = n.Key.questionId,
                            Count = n.Count()
                        }).OrderByDescending(x => x.Count).ToList();

                var secondTotalAttempats = secondBucketCounts;
                if ((secondTotalAttempats == null || secondTotalAttempats.Count == 0) && (secondHeaderItem != null && secondHeaderItem.Count > 0))
                {
                    secondTotalAttempats = secondHeaderItem;
                }
                else if (secondTotalAttempats != null && secondTotalAttempats.Count > 0 && (secondHeaderItem != null && secondHeaderItem.Count > 0))
                {
                    secondTotalAttempats = (from fh in secondHeaderItem
                                            join fb in secondBucketCounts
                                            on new { fh.label, fh.quesion } equals new { fb.label, fb.quesion }
                                            select new { label = fb.label, quesion = fb.quesion, Count = (fb.Count + fh.Count) })
                               .ToList();
                }

                var secondBucketsAttempts = secondTotalAttempats.GroupBy(n => new { n.Count })
                        .Select(n => new
                        {
                            label = n.Key.Count,
                            Count = n.Count()
                        }).OrderByDescending(x => x.Count).Take(5).ToList();

                foreach (var bucket in secondBucketsAttempts)
                {
                    secondBucketTotalAttempts.Add(bucket.label.ToString(), bucket.Count);
                }
                #endregion Second Bucket Attempts

                #region Thirds Bucket Attempts

                var thirdHeaderItem = thirdHeaderItems.GroupBy(n => new { questionId = n.questionId, participantId = n.participantId })
                            .Select(n => new
                            {
                                label = n.Key.participantId,
                                quesion = n.Key.questionId,
                                Count = n.Count()
                            }).OrderByDescending(x => x.Count).ToList();


                var thirdBucketCounts = incorrectTagsDNDBuckets.Where(x => x.bucketNumber == 3).GroupBy(n => new { questionId = n.questionId, participantId = n.participantId })
                        .Select(n => new
                        {
                            label = n.Key.participantId,
                            quesion = n.Key.questionId,
                            Count = n.Count()
                        }).OrderByDescending(x => x.Count).ToList();

                var thirdTotalAttempats = thirdBucketCounts;
                if ((thirdTotalAttempats == null || thirdTotalAttempats.Count == 0) && (thirdHeaderItem != null && thirdHeaderItem.Count > 0))
                {
                    thirdTotalAttempats = thirdHeaderItem;
                }
                else if (thirdTotalAttempats != null && thirdTotalAttempats.Count > 0 && (thirdHeaderItem != null && thirdHeaderItem.Count > 0))
                {
                    thirdTotalAttempats = (from fh in thirdHeaderItem
                                           join fb in thirdBucketCounts
                                           on new { fh.label, fh.quesion } equals new { fb.label, fb.quesion }
                                           select new { label = fb.label, quesion = fb.quesion, Count = (fb.Count + fh.Count) })
                               .ToList();
                }

                var thirdBucketsAttempts = thirdTotalAttempats.GroupBy(n => new { n.Count })
                        .Select(n => new
                        {
                            label = n.Key.Count,
                            Count = n.Count()
                        }).OrderByDescending(x => x.Count).Take(5).ToList();

                foreach (var bucket in thirdBucketsAttempts)
                {
                    thirdBucketTotalAttempts.Add(bucket.label.ToString(), bucket.Count);
                }
                #endregion Third Bucket Attempts

                #region Fourth Bucket Attempts
                var fourthHeaderItem = fourthHeaderItems.GroupBy(n => new { questionId = n.questionId, participantId = n.participantId })
                            .Select(n => new
                            {
                                label = n.Key.participantId,
                                quesion = n.Key.questionId,
                                Count = n.Count()
                            }).OrderByDescending(x => x.Count).ToList();


                var fourthBucketCounts = incorrectTagsDNDBuckets.Where(x => x.bucketNumber == 4).GroupBy(n => new { questionId = n.questionId, participantId = n.participantId })
                        .Select(n => new
                        {
                            label = n.Key.participantId,
                            quesion = n.Key.questionId,
                            Count = n.Count()
                        }).OrderByDescending(x => x.Count).ToList();

                var fourthTotalAttempats = fourthBucketCounts;
                if ((fourthTotalAttempats == null || fourthTotalAttempats.Count == 0) && (fourthHeaderItem != null && fourthHeaderItem.Count > 0))
                {
                    fourthTotalAttempats = fourthHeaderItem;
                }
                else if (fourthTotalAttempats != null && fourthTotalAttempats.Count > 0 && (fourthHeaderItem != null && fourthHeaderItem.Count > 0))
                {
                    fourthTotalAttempats = (from fh in fourthHeaderItem
                                            join fb in fourthBucketCounts
                                            on new { fh.label, fh.quesion } equals new { fb.label, fb.quesion }
                                            select new { label = fb.label, quesion = fb.quesion, Count = (fb.Count + fh.Count) })
                               .ToList();
                }

                var fourthBucketsAttempts = fourthTotalAttempats.GroupBy(n => new { n.Count })
                        .Select(n => new
                        {
                            label = n.Key.Count,
                            Count = n.Count()
                        }).OrderByDescending(x => x.Count).Take(5).ToList();

                foreach (var bucket in fourthBucketsAttempts)
                {
                    fourthBucketTotalAttempts.Add(bucket.label.ToString(), bucket.Count);
                }
                #endregion Fourth Bucket Attempts

                if (incorrectTagsDNDBuckets != null && incorrectTagsDNDBuckets.Count > 0)
                {
                    #region Buckets Common Mistakes
                    var firstBuckets = incorrectTagsDNDBuckets.Where(x => x.bucketNumber == 1).GroupBy(n => new { n.randomizedSequenceId })
                            .Select(n => new
                            {
                                label = n.Key.randomizedSequenceId,
                                Count = n.Count()
                            }).OrderByDescending(x => x.Count).Take(5).ToList();
                    foreach (var bucket in firstBuckets)
                    {
                        firstBucketMistakes.Add(bucket.label.ToString(), bucket.Count);
                    }

                    var secondBuckets = incorrectTagsDNDBuckets.Where(x => x.bucketNumber == 2).GroupBy(n => new { n.randomizedSequenceId })
                        .Select(n => new
                        {
                            label = n.Key.randomizedSequenceId,
                            Count = n.Count()
                        }).OrderByDescending(x => x.Count).Take(5).ToList();
                    foreach (var bucket in secondBuckets)
                    {
                        secondBucketMistakes.Add(bucket.label.ToString(), bucket.Count);
                    }

                    var thirdBuckets = incorrectTagsDNDBuckets.Where(x => x.bucketNumber == 3).GroupBy(n => new { n.randomizedSequenceId })
                        .Select(n => new
                        {
                            label = n.Key.randomizedSequenceId,
                            Count = n.Count()
                        }).OrderByDescending(x => x.Count).Take(5).ToList();
                    foreach (var bucket in secondBuckets)
                    {
                        thirdBucketMistakes.Add(bucket.label.ToString(), bucket.Count);
                    }

                    var fourthBuckets = incorrectTagsDNDBuckets.Where(x => x.bucketNumber == 4).GroupBy(n => new { n.randomizedSequenceId })
                        .Select(n => new
                        {
                            label = n.Key.randomizedSequenceId,
                            Count = n.Count()
                        }).OrderByDescending(x => x.Count).Take(5).ToList();
                    foreach (var bucket in secondBuckets)
                    {
                        fourthBucketMistakes.Add(bucket.label.ToString(), bucket.Count);
                    }
                    #endregion Buckets Common Mistakes

                    #region Buckets First Mistake

                    var firstmistake = incorrectTagsDNDBuckets.Where(x => x.bucketNumber == 1).ToList();

                    var firstSeqID = firstmistake != null && firstmistake.Count > 0 ? firstmistake[0].randomizedSequenceId : 0;
                    var count = firstmistake != null && firstmistake.Count > 0 ? firstmistake.Where(x => x.randomizedSequenceId == firstSeqID).Count() : 0;
                    firstBucketFirstMistakes.Add(firstSeqID.ToString(), count);

                    var secondtmistake = incorrectTagsDNDBuckets.Where(x => x.bucketNumber == 2).ToList();

                    var secondSeqID = firstmistake != null && firstmistake.Count > 0 ? firstmistake[0].randomizedSequenceId : 0;
                    var secondcount = firstmistake != null && firstmistake.Count > 0 ? firstmistake.Where(x => x.randomizedSequenceId == secondSeqID).Count() : 0;
                    secondBucketFirstMistakes.Add(secondSeqID.ToString(), secondcount);

                    var thirdmistake = incorrectTagsDNDBuckets.Where(x => x.bucketNumber == 3).ToList();

                    var thirdSeqID = firstmistake != null && firstmistake.Count > 0 ? firstmistake[0].randomizedSequenceId : 0;
                    var thirdcount = firstmistake != null && firstmistake.Count > 0 ? firstmistake.Where(x => x.randomizedSequenceId == thirdSeqID).Count() : 0;
                    thirdBucketFirstMistakes.Add(thirdSeqID.ToString(), thirdcount);

                    var fourthmistake = incorrectTagsDNDBuckets.Where(x => x.bucketNumber == 4).ToList();

                    var fourthSeqID = firstmistake != null && firstmistake.Count > 0 ? firstmistake[0].randomizedSequenceId : 0;
                    var fourthcount = firstmistake != null && firstmistake.Count > 0 ? firstmistake.Where(x => x.randomizedSequenceId == fourthSeqID).Count() : 0;
                    fourthBucketFirstMistakes.Add(fourthSeqID.ToString(), fourthcount);
                    #endregion Buckets First Mistake
                }

                #region Buckets Fields


                dynamic questionFields = new
                {
                    score = qmaxScore,
                    averageScore = qaverageScore,
                    scoreChart = new
                    {
                        labels = new[] { lstqno },
                        data = new[] { chartQuesRanges }
                    },
                    firstBucketCommonMistakes = new
                    {
                        label = firstBucketMistakes != null && firstBucketMistakes.Count > 0 ? firstBucketMistakes.Keys.ToArray() : null,
                        data = firstBucketMistakes != null && firstBucketMistakes.Count > 0 ? firstBucketMistakes.Values.ToArray() : null,
                    },
                    secondBucketCommonMistakes = new
                    {
                        label = secondBucketMistakes != null && secondBucketMistakes.Count > 0 ? secondBucketMistakes.Keys.ToArray() : null,
                        data = secondBucketMistakes != null && secondBucketMistakes.Count > 0 ? secondBucketMistakes.Values.ToArray() : null,
                    },
                    thirdBucketCommonMistakes = new
                    {
                        label = thirdBucketMistakes != null && thirdBucketMistakes.Count > 0 ? thirdBucketMistakes.Keys.ToArray() : null,
                        data = thirdBucketMistakes != null && thirdBucketMistakes.Count > 0 ? thirdBucketMistakes.Values.ToArray() : null,
                    },
                    fourthBucketCommonMistakes = new
                    {
                        label = fourthBucketMistakes != null && fourthBucketMistakes.Count > 0 ? fourthBucketMistakes.Keys.ToArray() : null,
                        data = fourthBucketMistakes != null && fourthBucketMistakes.Count > 0 ? fourthBucketMistakes.Values.ToArray() : null,
                    },
                    firstBucketFirstWrongAttempt = new
                    {
                        label = firstBucketFirstMistakes != null && firstBucketFirstMistakes.Count > 0 ? firstBucketFirstMistakes.Keys.ToArray() : null,
                        data = firstBucketFirstMistakes != null && firstBucketFirstMistakes.Count > 0 ? firstBucketFirstMistakes.Values.ToArray() : null,
                    },
                    secondBucketFirstWrongAttempt = new
                    {
                        label = secondBucketFirstMistakes != null && secondBucketFirstMistakes.Count > 0 ? secondBucketFirstMistakes.Keys.ToArray() : null,
                        data = secondBucketFirstMistakes != null && secondBucketFirstMistakes.Count > 0 ? secondBucketFirstMistakes.Values.ToArray() : null,
                    },
                    thirdBucketFirstWrongAttempt = new
                    {
                        label = thirdBucketFirstMistakes != null && thirdBucketFirstMistakes.Count > 0 ? thirdBucketFirstMistakes.Keys.ToArray() : null,
                        data = thirdBucketFirstMistakes != null && thirdBucketFirstMistakes.Count > 0 ? thirdBucketFirstMistakes.Values.ToArray() : null,
                    },
                    fourthBucketFirstWrongAttempt = new
                    {
                        label = fourthBucketFirstMistakes != null && fourthBucketFirstMistakes.Count > 0 ? fourthBucketFirstMistakes.Keys.ToArray() : null,
                        data = fourthBucketFirstMistakes != null && fourthBucketFirstMistakes.Count > 0 ? fourthBucketFirstMistakes.Values.ToArray() : null,
                    },
                    firstBucketTotalNumOfAttempts = new
                    {
                        label = firstBucketTotalAttempts != null && firstBucketTotalAttempts.Count > 0 ? firstBucketTotalAttempts.Keys.ToArray() : null,
                        data = firstBucketTotalAttempts != null && firstBucketTotalAttempts.Count > 0 ? firstBucketTotalAttempts.Values.ToArray() : null,
                    },
                    secondBucketTotalNumOfAttempts = new
                    {
                        label = secondBucketTotalAttempts != null && secondBucketTotalAttempts.Count > 0 ? secondBucketTotalAttempts.Keys.ToArray() : null,
                        data = secondBucketTotalAttempts != null && secondBucketTotalAttempts.Count > 0 ? secondBucketTotalAttempts.Values.ToArray() : null,
                    },
                    thirdBucketTotalNumOfAttempts = new
                    {
                        label = thirdBucketTotalAttempts != null && thirdBucketTotalAttempts.Count > 0 ? thirdBucketTotalAttempts.Keys.ToArray() : null,
                        data = thirdBucketTotalAttempts != null && thirdBucketTotalAttempts.Count > 0 ? thirdBucketTotalAttempts.Values.ToArray() : null,
                    },
                    fourthBucketTotalNumOfAttempts = new
                    {
                        label = fourthBucketTotalAttempts != null && fourthBucketTotalAttempts.Count > 0 ? fourthBucketTotalAttempts.Keys.ToArray() : null,
                        data = fourthBucketTotalAttempts != null && fourthBucketTotalAttempts.Count > 0 ? fourthBucketTotalAttempts.Values.ToArray() : null,
                    }
                };
                #endregion Buckets Fields

                questions.Add(questionFields);
            }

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
