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
using WMPLib;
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
        public async Task<IActionResult> GetTest(string token)
        {
            try
            {
                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                UserTest usertest = await GetTestDetails(token, userId);

                if (usertest != null)
                {
                    return Ok(new
                    {
                        test = usertest,
                        status_code = "FETCH_SINGLE_TEST_SUCCESS"
                    });
                }
                else
                {
                    return NotFound(new
                    {
                        status_code = "FETCH_SINGLE_TEST_FAILED",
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
        public async Task<IActionResult> GetTestResponse(string token)
        {
            try
            {
                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                UserTest usertest = await GetTestDetails(token, userId);

                if (usertest != null)
                {
                    return Ok(new
                    {
                        test = usertest,
                        status_code = "FRONTEND_FETCH_SINGLE_RESPONSE_SUCCESS"
                    });
                }
                else
                {
                    return NotFound(new
                    {
                        status_code = "FRONTEND_FETCH_SINGLE_RESPONSE_FAILED",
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

                    return Ok(new
                    {
                        serverDateTime = DateTime.UtcNow,
                        response = usertest,
                        status_code = "FRONTEND_CREATE_RESPONSE_SUCCESS"
                    });
                }
                else
                {
                    return Ok(new
                    {
                        serverDateTime = DateTime.UtcNow,
                        message = "INVALID_TOKEN",
                        status_code = "FRONTEND_CREATE_RESPONSE_FAILED"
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

                    return Ok(new
                    {
                        serverDateTime = DateTime.UtcNow,
                        response = usertest,
                        status_code = "FRONTEND_CREATE_RESPONSE_SUCCESS"
                    });
                }
                else
                {
                    return Ok(new
                    {
                        serverDateTime = DateTime.UtcNow,
                        message = "INVALID_TOKEN",
                        status_code = "FRONTEND_CREATE_RESPONSE_FAILED"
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
                return Ok(new
                {
                    response = d,
                    status_code = "FRONTEND_PARTICIPANT_RESPONSE_SUMMARY_RESPONSE_SUCCESS"
                });
            }
            else
            {
                return Ok(new
                {
                    message = "",
                    status_code = "FRONTEND_PARTICIPANT_RESPONSE_SUMMARY_RESPONSE_FAILED"
                });
            }

        }

        [HttpGet]
        [Route("cms/visualization/{token}")]
        public async Task<IActionResult> CMSVisualization(string token)
        {
            var lstTest = await _testsService.GetAsyncAllByToken(token);

            var finishedTestsList = lstTest.Where(x => x.isFinished == true).ToList();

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

            var newLstQuestions = userTestQuestions.GroupBy(t => new { ID = t.Id, Title = t.promptEn, seqId = t.sequenceId })
                .Select(g => new
                {
                    AverageScore = g.Average(p => p.gainScore),
                    ID = g.Key.ID,
                    Title = g.Key.Title,
                    seqId = g.Key.seqId,
                }).ToList().OrderBy(x => x.seqId);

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

            return Ok(new
            {
                data = new
                {
                    submission = submission,
                    overallPerformance = overallPerformance,
                    token=token,
                },
                message = "",
                status_code = "VISUALIZE_RESULTS_SUCCESS",
                serverDateTime = DateTime.UtcNow
            });
        }

        #endregion
    }
}
