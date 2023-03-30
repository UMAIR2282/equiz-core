using ClosedXML.Excel;
using DnsClient.Protocol;
using EQuiz.BAL.Services;
using EQuiz.DAL.Models;
using EQuiz.Objects;
using EQuiz.StringHelper;
using EQuiz.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Microsoft.VisualBasic;
using MongoDB.Driver;
using Serilog.Parsing;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Diagnostics;
using System.Formats.Asn1;
using System.IdentityModel.Tokens.Jwt;
using System.IO;
using System.Linq.Expressions;
using System.Net;
using System.Reflection;
using System.Security.Authentication;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using static MongoDB.Bson.Serialization.Serializers.SerializerHelper;
using static System.Net.Mime.MediaTypeNames;

namespace EQuiz.Controllers
{
    [Route("api")]
    [ApiController]
    public class UserTestController : ControllerBase
    {
        private readonly TestsService _testsService;
        private readonly ILogger<ParticipantController> _logger;
        [Obsolete]
        private Microsoft.AspNetCore.Hosting.IHostingEnvironment _hostingEnvironment;
        private string projectRootFolder;

        private readonly AudioFilesProcessor _audioFileProcessor;

        [Obsolete]
        public UserTestController(TestsService testsService, ILogger<ParticipantController> logger, Microsoft.AspNetCore.Hosting.IHostingEnvironment hostingEnvironment, AudioFilesProcessor audioFileProcessor)
        {
            _testsService = testsService;
            _logger = logger;
            _hostingEnvironment = hostingEnvironment;
            projectRootFolder = hostingEnvironment.ContentRootPath;
            _audioFileProcessor = audioFileProcessor;

        }

        #region Test

        [HttpGet]
        [Route("frontend/test/{token}")]
        [Authorize(Roles = "Participant,Tester")]
        public async Task<IActionResult> GetTest(string token)
        {
            try
            {
                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                UserTest usertest = await GetTestDetails(token, userId);

                if (usertest != null)
                {
                    return Ok(new UserTestDetailDto
                    {
                        test = usertest,
                        status_code = Resources.Resources.FrontendTestGetSuccessCode
                    });
                }
                else
                {
                    return NotFound(new UserTestDetailDto
                    {
                        status_code = Resources.Resources.FrontendTestGetFailureCode,
                        serverDateTime = DateTime.UtcNow
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpGet]
        [Route("frontend/response/{token}")]
        [Authorize(Roles = "Participant,Tester")]
        public async Task<IActionResult> GetTestResponse(string token)
        {
            try
            {
                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                UserTest usertest = await GetTestDetails(token, userId);

                if (usertest != null)
                {
                    return Ok(new UserTestDetailDto
                    {
                        test = usertest,
                        status_code = Resources.Resources.FrontendResponseGetSuccessCode
                    });
                }
                else
                {
                    return NotFound(new UserTestDetailDto
                    {
                        status_code = Resources.Resources.FrontendResponseGetFailureCode,
                        serverDateTime = DateTime.UtcNow
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpGet]
        [Route("GetTestDetails")]
        public async Task<UserTest> GetTestDetails(string token, string userId)
        {


            Test test = new Test();
            UserTest usertest = await _testsService.GetUserTestAsyncByToken(token, userId);

            if (usertest == null)
            {
                test = await _testsService.GetAsyncByToken(token);

                usertest = new UserTest();

                CommonFunctions.MatchAndMap(test, usertest);
                if (test != null && test.questions != null && test.questions.Count > 0)
                {
                    List<UserTestQuestion> userTestQuestions = new List<UserTestQuestion>();
                    foreach (var item in test.questions)
                    {
                        UserTestQuestion userTestQuestion = new UserTestQuestion();
                        CommonFunctions.MatchAndMap(item, userTestQuestion);
                        userTestQuestions.Add(userTestQuestion);
                    }
                    usertest.questions = userTestQuestions;

                    usertest.UserId = userId;
                    usertest.TestId = test.Id;
                    usertest.Id = null;

                    var testId = _testsService.UpsertUserTestAsync(usertest);
                }

                usertest = await _testsService.GetUserTestAsyncByToken(token, userId);
            }
            if (usertest != null)
            {
                var isRandomize = usertest.additionalDetails.isRandomizeQuestions;
                if (isRandomize)
                {
                    var answeredQuestions = usertest.questions.Where(x => x.hasAnswered == true).OrderBy(x => x.sequenceId).ToList();

                    var unAnsweredQuestions = usertest.questions.Where(x => x.hasAnswered == false).Select(m => new { Model = m, RandomId = Guid.NewGuid() })
                        .OrderByDescending(m => m.RandomId)
                        .Select(m => m.Model)
                        .ToList();

                    usertest.questions = answeredQuestions;

                    usertest.questions.AddRange(unAnsweredQuestions);
                }
            }
            return usertest;
        }

        [HttpPost]
        [Route("frontend/response/{token}")]
        [Authorize(Roles = "Participant,Tester")]
        public async Task<IActionResult> CreateTest(string token, UserTest response)
        {
            try
            {
                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                UserTest usertest = await _testsService.GetUserTestAsyncByToken(token, userId);

                if (usertest != null && usertest.questions.Count > 0 && response != null && response.token != null && response.questions != null && response.questions.Count > 0)
                {
                    response = CommonFunctions.CalculateFinalScore(response, usertest);

                    if (response != null && response.isFinished == true)
                    {
                        response.finishedOn = DateTime.UtcNow;
                    }

                    var testID = await _testsService.UpsertUserTestAsync(response);
                    usertest = await _testsService.GetUserTestAsyncByToken(token, userId);

                    return Ok(new UserTestDetailDto
                    {
                        serverDateTime = DateTime.UtcNow,
                        response = usertest,
                        status_code = Resources.Resources.FrontendResponsePostSuccessCode
                    });
                }
                else
                {
                    return Ok(new UserTestDetailDto
                    {
                        serverDateTime = DateTime.UtcNow,
                        message = Resources.Resources.FrontendResponsePostFailureMessage,
                        status_code = Resources.Resources.FrontendResponsePostFailureCode
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpPut]
        [Route("frontend/response/{token}")]
        [Authorize(Roles = "Participant,Tester")]
        public async Task<IActionResult> UpdateTest(string token, UserTest response)
        {
            try
            {
                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                UserTest usertest = await _testsService.GetUserTestAsyncByToken(token, userId);

                if (usertest != null && usertest.questions.Count > 0 && response != null && response.token != null && response.questions != null && response.questions.Count > 0)
                {
                    response = CommonFunctions.CalculateFinalScore(response, usertest);
                    var testID = await _testsService.UpsertUserTestAsync(response);
                    usertest = await _testsService.GetUserTestAsyncByToken(token, userId);

                    return Ok(new UserTestDetailDto
                    {
                        serverDateTime = DateTime.UtcNow,
                        response = usertest,
                        status_code = Resources.Resources.FrontendResponsePutSuccessCode
                    });
                }
                else
                {
                    return Ok(new UserTestDetailDto
                    {
                        serverDateTime = DateTime.UtcNow,
                        message = Resources.Resources.FrontendResponsePutFailureMessage,
                        status_code = Resources.Resources.FrontendResponsePutFailureCode
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpPatch]
        [Route("frontend/response/{token}")]
        [Authorize(Roles = "Misc,Tester")]
        public async Task<IActionResult> UpdateTestFields(UserTest test, string token)
        {
            try
            {
                if (test != null)
                {
                    string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;
                    test.UserId = userId;


                    UserTest usertest = await _testsService.GetUserTestAsyncByToken(token, userId);

                    var response = CommonFunctions.CalculateFinalScore(test, usertest);

                    if (usertest != null && usertest.questions.Count > 0 && response != null && response.token != null && response.questions != null && response.questions.Count > 0)
                    {
                        await _testsService.UpdateUserTestQuestion(response, token);


                        return Ok(new UserTestDetailDto
                        {
                            token = token,
                            status_code = Resources.Resources.FrontendResponsePatchSuccessCode
                        });
                    }
                    else
                    {
                        return Ok(new UserTestDetailDto
                        {
                            serverDateTime = DateTime.UtcNow,
                            message = Resources.Resources.FrontendResponsePutFailureMessage,
                            status_code = Resources.Resources.FrontendResponsePatchFailureCode
                        });
                    }

                }
                else
                {
                    return Ok(new UserTestDetailDto
                    {
                        token = token,
                        message = Resources.Resources.FrontendResponsePutFailureMessage,
                        status_code = Resources.Resources.FrontendResponsePatchFailureCode
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpGet]
        [Route("frontend/response/history")]
        [Authorize(Roles = "Participant,Tester")]
        public async Task<IActionResult> ResponseHistory()
        {
            string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;
            var lstTest = await _testsService.GetUserTestsResponseHistory(userId);

            IDictionary<string, List<TestHistoryViewModel>> d = new Dictionary<string, List<TestHistoryViewModel>>();

            List<TestHistoryViewModel> lstCompTestHistoryViewModel = new List<TestHistoryViewModel>();
            List<TestHistoryViewModel> lstProgressTestHistoryViewModel = new List<TestHistoryViewModel>();
            if (lstTest != null && lstTest.Count > 0)
            {
                foreach (var item in lstTest.Where(x => x.isFinished == true))
                {
                    TestHistoryViewModel testHistoryViewModel = new TestHistoryViewModel();
                    testHistoryViewModel.testName = item.name;
                    testHistoryViewModel.testToken = item.token;
                    testHistoryViewModel.numCompletedQuestions = item.questions.Where(x => x.hasAnswered == true).Count();
                    testHistoryViewModel.totalNumQuestions = item.questions.Count();
                    testHistoryViewModel.score = Convert.ToDecimal(item.questions.Where(x => x.hasAnswered == true).Sum(x => x.gainScore));
                    testHistoryViewModel.maxScore = Convert.ToDecimal(item.questions.Sum(x => x.score));
                    lstCompTestHistoryViewModel.Add(testHistoryViewModel);
                }

                foreach (var item in lstTest.Where(x => x.isFinished == false))
                {
                    TestHistoryViewModel testHistoryViewModel = new TestHistoryViewModel();
                    testHistoryViewModel.testName = item.name;
                    testHistoryViewModel.testToken = item.token;
                    testHistoryViewModel.numCompletedQuestions = item.questions.Where(x => x.hasAnswered == true).Count();
                    testHistoryViewModel.totalNumQuestions = item.questions.Count();
                    testHistoryViewModel.score = Convert.ToDecimal(item.questions.Where(x => x.hasAnswered == true).Sum(x => x.gainScore));
                    testHistoryViewModel.maxScore = Convert.ToDecimal(item.questions.Sum(x => x.score));
                    lstProgressTestHistoryViewModel.Add(testHistoryViewModel);
                }


                d.Add(new KeyValuePair<string, List<TestHistoryViewModel>>("completed", lstCompTestHistoryViewModel));
                d.Add(new KeyValuePair<string, List<TestHistoryViewModel>>("inProgress", lstProgressTestHistoryViewModel));
                return Ok(new UserTestDetailDto
                {
                    response = d,
                    status_code = Resources.Resources.FrontendResponseHistoryGetSuccessCode
                });
            }
            else
            {
                return Ok(new UserTestDetailDto
                {
                    message = "",
                    status_code = Resources.Resources.FrontendResponseHistoryGetFailureCode
                });
            }

        }

        [HttpGet]
        [Route("cms/visualization/{token}")]
        [Authorize(Roles = "Participant,Tester")]
        public async Task<IActionResult> CMSVisualization(string token)
        {
            var lstTest = await _testsService.GetAsyncAllByToken(token);

            var finishedTestsList = lstTest.Where(x => x.isFinished == true).ToList();
            var inprogressTestsList = lstTest.Where(x => x.isFinished == false).ToList();

            List<UserTestViewModel> lstUserTestViewModel = new List<UserTestViewModel>();
            List<UserTestQuestion> userTestQuestions = new List<UserTestQuestion>();

            foreach (var item in finishedTestsList)
            {
                UserTestViewModel userTestViewModel = new UserTestViewModel();

                userTestViewModel.TotalScoregained = Convert.ToDecimal(item.questions.Where(x => x.hasAnswered == true).Sum(x => x.gainScore));
                userTestViewModel.AvergaeTimeSpent = item.finishedOn != null ? item.finishedOn.Value.Subtract(item.lastModifiedDate.Value).TotalSeconds : 0;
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

                var selectorCorrect = currentQuestions.Where(x => x.interfaceTag.ToLower() == "selector").GroupBy(n => n.isCorrect)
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

                var commonMistakes1 = currentQuestions.Where(x => x.isCorrect == false).GroupBy(n => new { n.interfaceTag, answer = n.answer })
                             .Select(n => new
                             {
                                 interfaceTag = n.Key,
                                 answer = n.Key.answer,
                                 Count = n.Count()
                             }).ToList();

                dynamic commonMistakeLabels = new List<dynamic>();
                dynamic commonMistakeData = new List<dynamic>();

                foreach (var cques in commonMistakes1)
                {
                    commonMistakeLabels.Add(cques.answer);
                    commonMistakeData.Add(cques.Count);
                }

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

            dynamic overallPerformance = new
            {
                maxScore = maxScore,
                averageScore = averageScore,
                averageTime = averageTime,
                averageScoreByQuestion = new
                {
                    labels = quesTitles,
                    data = quesScores
                },
                totalScore = new
                {
                    labels = new[] { lstno },
                    data = new[] { chartRanges }
                }
            };

            var CompSubmissionsCount = await _testsService.GetCompSubmissionsCount(token);
            var InprogressSubmissionsCount = await _testsService.GetInprogressSubmissionsCount(token);

            dynamic submission = new
            {
                completed = CompSubmissionsCount,
                inProgress = InprogressSubmissionsCount
            };

            var testName = lstTest != null && lstTest.Count > 0 ? lstTest[0].name : string.Empty;

            if (finishedTestsList.Count == 0 && inprogressTestsList.Count > 0)
            {
                return Ok(new UserTestDataResponseDto
                {
                    data = new UserTestDataDto
                    {
                        token = token,
                        name = testName,
                        submission = submission,
                    },
                    status_code = Resources.Resources.CMSVisualizationGetSuccessCode,
                    serverDateTime = DateTime.UtcNow
                });
            }

            if (finishedTestsList.Count > 0 && inprogressTestsList.Count > 0)
            {
                return Ok(new UserTestDataResponseDto
                {
                    data = new UserTestDataDto
                    {
                        token = token,
                        name = testName,
                        submission = submission,
                        overallPerformance = overallPerformance,
                        questions = questions,

                    },
                    message = "",
                    status_code = Resources.Resources.CMSVisualizationGetSuccessCode,
                    serverDateTime = DateTime.UtcNow
                });
            }

            return Ok(new UserTestDataResponseDto
            {
                data = new UserTestDataDto
                {
                    submission = submission,
                },
                status_code = Resources.Resources.CMSVisualizationGetSuccessCode,
                serverDateTime = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("cms/test/result/{token}")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> GetTestResult(string token)
        {
            try
            {
                var lstTestResult = await _testsService.GetAsyncTestResult(token);

                if(lstTestResult?.Count <= 0)
                {
                    return NotFound(new UserTestDetailDto
                    {
                        message = Resources.Resources.CMSTestResultGetNotFoundMessage,
                        status_code = Resources.Resources.CMSTestResultGetFailureCode
                    });
                }

                var test = lstTestResult.GroupBy(t => new { token = t.token }, (key, g) => g.OrderByDescending(y => y.token).First()).OrderBy(x => x.token).FirstOrDefault();

                List<ParticipantQuestionScore> participantQuestionScores = new List<ParticipantQuestionScore>();

                foreach (var item in lstTestResult)
                {
                    var prticipant = item.Participant;

                    var testQuestions = item.questions;
                    foreach (var ques in testQuestions)
                    {
                        ParticipantQuestionScore participantQuestionScore = new ParticipantQuestionScore();
                        participantQuestionScore.StudentId = prticipant != null && prticipant.Count > 0 ? prticipant.FirstOrDefault().Identifier : "";
                        participantQuestionScore.score = ques.score;
                        participantQuestionScore.gainScore = ques.gainScore;
                        participantQuestionScore.Attempts = ques.totalNoOfAttempts;
                        participantQuestionScore.score = ques.gainScore;
                        participantQuestionScore.SequenceId = ques.sequenceId;
                        participantQuestionScore.QuestionTitle = ques.promptEn;
                        participantQuestionScores.Add(participantQuestionScore);
                    }
                }

                var questionsGroup = participantQuestionScores.GroupBy(t => new { SequenceId = t.SequenceId }, (key, g) => g.OrderByDescending(y => y.SequenceId).First()).OrderBy(x => x.SequenceId).ToList();

                var questionTitlesGroup = participantQuestionScores.GroupBy(t => new { SequenceId = t.SequenceId, QuestionTitle = t.QuestionTitle }, (key, g) => g.OrderByDescending(y => y.SequenceId).First()).OrderBy(x => x.SequenceId).ToList();

                string folderPath = Path.Combine(projectRootFolder.ToString(), ConfigFile.TestResultsFolder);
                string fileName = "results-" + token + "-" + DateTime.UtcNow.ToString("o").Replace(".", "-").Replace(":", "-") + ".xlsx";
                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);
                var filePath = $"{folderPath}\\" + fileName + "";

                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }

                var workbook = new XLWorkbook();

                string WorksheetTestDetails = "Test Details";


                workbook.AddWorksheet(WorksheetTestDetails);
                var td = workbook.Worksheet(WorksheetTestDetails);


                td.Cell(1, 1).SetValue("Name");
                td.Cell(1, 2).SetValue("Token");
                td.Cell(1, 3).SetValue("Finished On");


                td.Cell(2, 1).SetValue(test.name);
                td.Cell(2, 2).SetValue(test.token);
                td.Cell(2, 3).SetValue(test.finishedOn.ToString("o"));

                td.Cell(4, 1).SetValue("Question Title");
                td.Cell(4, 2).SetValue("Sequence No");

                int xx = 5;
                foreach (var item in questionTitlesGroup)
                {
                    td.Cell(xx, 1).SetValue(item.QuestionTitle);
                    td.Cell(xx, 2).SetValue(item.SequenceId);
                    xx = xx + 1;
                }

                td.Columns().AdjustToContents();
                td.Row(1).Style.Font.Bold = true;
                td.Row(4).Style.Font.Bold = true;

                foreach (var item in questionsGroup)
                {
                    string WorksheetTitle = "Results-" + item.SequenceId;


                    workbook.AddWorksheet(WorksheetTitle);
                    var ws = workbook.Worksheet(WorksheetTitle);

                    Dictionary<List<int>, string> result = new Dictionary<List<int>, string>();
                    int x = 1;
                    int y = 1;

                    ws.Cell(1, 1).SetValue("Student Id");
                    ws.Cell(1, 2).SetValue("Attempts");
                    ws.Cell(1, 3).SetValue("Score");

                    x = 2;
                    y = 1;
                    foreach (var ques in participantQuestionScores.Where(x => x.SequenceId == item.SequenceId))
                    {
                        ws.Cell(x, 1).SetValue(ques.StudentId);
                        ws.Cell(x, 2).SetValue(ques.Attempts);
                        ws.Cell(x, 3).SetValue(ques.gainScore);
                        x = x + 1;
                    }
                    
                    /*
                    foreach (var ques in participantQuestionScores.Where(x => x.SequenceId == item.SequenceId))
                    {
                        ws.Cell(x, y).SetValue("Student Id");
                        y = y + 1;
                        ws.Cell(x, y).SetValue("Attempts");
                        y = y + 1;
                        ws.Cell(x, y).SetValue("Score");
                        y = y + 1;
                    }
                    x = 2;
                    y = 1;
                    foreach (var ques in participantQuestionScores.Where(x => x.SequenceId == item.SequenceId))
                    {
                        ws.Cell(x, y).SetValue(ques.StudentId);
                        y = y + 1;
                        ws.Cell(x, y).SetValue(ques.Attempts);
                        y = y + 1;
                        ws.Cell(x, y).SetValue(ques.score);
                        y = y + 1;
                    }
                    */
                    ws.Columns().AdjustToContents();
                    ws.Row(1).Style.Font.Bold = true;

                }
                workbook.SaveAs(filePath);

                return Ok(new UserTestDetailDto
                {
                    resultFile = ConfigFile.eQuizAPIBase + "/" + ConfigFile.TestResultsFolder + "/" + fileName,
                    status_code = Resources.Resources.CMSTestResultGetSuccessCode
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        #endregion
    }
}
