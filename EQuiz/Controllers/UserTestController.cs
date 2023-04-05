using ClosedXML.Excel;
using DnsClient.Protocol;
using EQuiz.BAL.Services;
using EQuiz.DAL.Models;
using EQuiz.Objects;
using EQuiz.BAL.Utils;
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
using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Math;
using DocumentFormat.OpenXml.Office2016.Drawing.ChartDrawing;

namespace EQuiz.Controllers
{
    [Route("api")]
    [ApiController]
    public class UserTestController : ControllerBase
    {
        private readonly TestsService _testsService;
        private readonly ILogger<UserTestController> _logger;
        [Obsolete]
        private Microsoft.AspNetCore.Hosting.IHostingEnvironment _hostingEnvironment;
        private string projectRootFolder;

        private readonly AudioFilesProcessor _audioFileProcessor;

        [Obsolete]
        public UserTestController(TestsService testsService, ILogger<UserTestController> logger, Microsoft.AspNetCore.Hosting.IHostingEnvironment hostingEnvironment, AudioFilesProcessor audioFileProcessor)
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
                    List<Question> lstTestQuestions = new List<Question>();
                    foreach (var item in usertest.questions)
                    {
                        Question testQuestion = new Question();
                        CommonFunctions.MatchAndMap(item, testQuestion);
                        lstTestQuestions.Add(testQuestion);
                    }

                    return Ok(new FrontEndTestDetailDto
                    {
                        test = new TestDetail { additionalDetails = usertest.additionalDetails, name = usertest.name, token = usertest.token },
                        questions = lstTestQuestions,
                        serverDateTime = DateTime.UtcNow,
                        status_code = Resources.Resources.FrontendTestGetSuccessCode
                    });
                }
                else
                {
                    return NotFound(new FrontEndTestDetailDto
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
                //userId = "63b41fc16e17a0e72105d164";

                UserTest usertest = await GetTestDetails(token, userId);

                if (usertest != null)
                {
                    return Ok(new UserTestDetailDto
                    {
                        serverDateTime = DateTime.UtcNow,
                        response = new
                        {
                            creationDate = usertest.createdDate,
                            isFinished = usertest.isFinished,
                            questionResponses = usertest.questions
                        },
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
                    usertest.lastModifiedDate = DateTime.UtcNow;
                    usertest.createdDate = DateTime.UtcNow;

                    var testId = _testsService.UpsertUserTestAsync(usertest);
                }

                usertest = await _testsService.GetUserTestAsyncByToken(token, userId);
            }
            if (usertest != null)
            {
                var isRandomize = usertest.additionalDetails.isRandomizeQuestions;
                if (isRandomize)
                {
                    var answeredQuestions = usertest.questions.Where(x => x.hasUpdated == true).ToList();

                    var unAnsweredQuestions = usertest.questions.Where(x => x.hasUpdated == false).Select(m => new { Model = m, RandomId = Guid.NewGuid() })
                        .OrderByDescending(m => m.RandomId)
                        .Select(m => m.Model)
                        .ToList();

                    var isRandomizeChoices = usertest.additionalDetails.isRandomizeChoices;
                    if (isRandomizeChoices)
                    {
                        foreach (var item in unAnsweredQuestions.Where(x => x.interfaceTag == InterfaceTags.Rhymification))
                        {
                            //var pairsSequenceIds = item.pairs.Select(x => x.sequenceId).ToList();

                            //var answeredSequenceIds = item.answers.Select(x => x.randomizedSequenceId).ToList();


                            //var unansweredPairs = item.pairs.Where(p => answeredSequenceIds.Any(ri => p.sequenceId != ri.Value)).Select(m => new { Model = m, RandomId = Guid.NewGuid() })
                            //    .OrderByDescending(m => m.RandomId)
                            //    .Select(m => m.Model).ToList();


                            var respSeqIds = item.answers.Select(a => a.randomizedSequenceId).ToList();

                            var queSeqIds = item.pairs.Select(p => p.sequenceId).ToList();

                            var remainingSeqIds = queSeqIds.Except(respSeqIds).ToList();

                            if (test.additionalDetails.isRandomizeChoices)

                            {
                                remainingSeqIds=remainingSeqIds.Select(m => new { Model = m, RandomId = Guid.NewGuid() })
                                .OrderByDescending(m => m.RandomId)
                                .Select(m => m.Model).ToList();
                            }

                            var finSeqIds = respSeqIds.Concat(remainingSeqIds).ToList();

                            item.pairs = item.pairs.OrderBy(a => finSeqIds.IndexOf(a.sequenceId)).ToList();
                            
                        }

                        foreach (var item in unAnsweredQuestions.Where(x => x.interfaceTag == InterfaceTags.Doppler))
                        {
                            var targetItems = item.targetItems.Select(m => new { Model = m, RandomId = Guid.NewGuid() })
                                .OrderByDescending(m => m.RandomId)
                                .Select(m => m.Model).ToList();

                            item.targetItems = targetItems;
                        }

                        foreach (var item in unAnsweredQuestions.Where(x => x.interfaceTag == InterfaceTags.Buckets))
                        {
                            var firstHeaderItems = item.firstHeaderItems.Select(m => new { Model = m, RandomId = Guid.NewGuid() })
                                .OrderByDescending(m => m.RandomId)
                                .Select(m => m.Model).ToList();
                            item.firstHeaderItems = firstHeaderItems;

                            var secondHeaderItems = item.secondHeaderItems.Select(m => new { Model = m, RandomId = Guid.NewGuid() })
                                .OrderByDescending(m => m.RandomId)
                                .Select(m => m.Model).ToList();
                            item.secondHeaderItems = secondHeaderItems;

                            var thirdHeaderItems = item.thirdHeaderItems.Select(m => new { Model = m, RandomId = Guid.NewGuid() })
                                .OrderByDescending(m => m.RandomId)
                                .Select(m => m.Model).ToList();
                            item.thirdHeaderItems = thirdHeaderItems;

                            var fourthHeaderItems = item.fourthHeaderItems.Select(m => new { Model = m, RandomId = Guid.NewGuid() })
                                .OrderByDescending(m => m.RandomId)
                                .Select(m => m.Model).ToList();
                            item.fourthHeaderItems = fourthHeaderItems;
                        }



                    }
                    usertest.questions = answeredQuestions;

                    usertest.questions.AddRange(unAnsweredQuestions);
                }
                else
                {
                    usertest.questions = usertest.questions.OrderBy(x => x.sequenceId).ToList();
                }
            }
            return usertest;
        }

        [HttpPost]
        [Route("frontend/response/{token}")]
        [Authorize(Roles = "Participant,Tester")]
        public async Task<IActionResult> CreateResponse(string token, UserTest response)
        {
            try
            {
                _logger.LogInformation("HttpPost frontend/response Token:: " + token + " ::Response:: " + response);
                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                UserTest usertest = await _testsService.GetUserTestAsyncByToken(token, userId);

                if (usertest != null && usertest.questions.Count > 0 && response != null && response.token != null && response.questions != null && response.questions.Count > 0)
                {
                    foreach (var item in response.questions)
                    {
                        item.hasUpdated = true;
                    }
                    if (response != null && response.isFinished == true)
                    {
                        response = CommonFunctions.CalculateFinalScore(response, usertest);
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
                _logger.LogInformation("HttpPost frontend/response Exception:: " + ex.StackTrace);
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
                _logger.LogInformation("HttpPut frontend/response Token:: " + token + " ::Response:: " + response);
                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                UserTest usertest = await _testsService.GetUserTestAsyncByToken(token, userId);

                if (usertest != null && usertest.questions.Count > 0 && response != null && response.token != null && response.questions != null && response.questions.Count > 0)
                {
                    foreach (var item in response.questions)
                    {
                        item.hasUpdated = true;
                    }
                    if (response.isFinished == true)
                    {
                        response = CommonFunctions.CalculateFinalScore(response, usertest);
                    }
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
                _logger.LogInformation("HttpPut frontend/response Exception:: " + ex.StackTrace);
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
                    _logger.LogInformation("HttpPatch frontend/response Token:: " + token + " ::test:: " + test);
                    string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;
                    test.UserId = userId;


                    UserTest usertest = await _testsService.GetUserTestAsyncByToken(token, userId);
                    var response = test;

                    if (response != null && response?.isFinished == false && response?.additionalDetails?.deadline?.dateTime != null && response?.additionalDetails?.deadline?.dateTime <= DateTime.Now)
                    {
                        response.isFinished = true;
                        response.finishedOn = DateTime.UtcNow;

                        foreach (var item in response.questions)
                        {
                            if (item.interfaceTag == InterfaceTags.Selector)
                            {
                                item.answer = string.Empty;
                            }
                            else if (item.interfaceTag == InterfaceTags.Gamification)
                            {
                                item.answer = string.Empty;
                            }
                            else if (item.interfaceTag == InterfaceTags.Rhymification)
                            {
                                foreach (var ans in item.answers)
                                {
                                    ans.chosenAnswer = "UnAttempted";
                                }
                            }
                            else if (item.interfaceTag == InterfaceTags.Doppler)
                            {
                                List<UserUnAttemptedTagsDNDPlain> userUnAttemptedTagsDNDPlains = new List<UserUnAttemptedTagsDNDPlain>();
                                UserUnAttemptedTagsDNDPlain userUnAttemptedTagsDNDPlain = new UserUnAttemptedTagsDNDPlain();
                                foreach (var targetItem in item.targetItems)
                                {
                                    userUnAttemptedTagsDNDPlain.randomizedSequenceId = targetItem.sequenceId;
                                    userUnAttemptedTagsDNDPlains.Add(userUnAttemptedTagsDNDPlain);
                                }
                                item.unAttemptedTagsDNDPlain = userUnAttemptedTagsDNDPlains;
                                item.targetTag = null;
                                item.incorrectTagsDNDPlain = null;
                            }
                            else if (item.interfaceTag == InterfaceTags.Buckets)
                            {
                                List<unAttemptedTagsDNDBucket> unAttemptedTagsDNDBuckets = new List<unAttemptedTagsDNDBucket>();
                                unAttemptedTagsDNDBucket unAttemptedTagsDNDBucket = new unAttemptedTagsDNDBucket();
                                foreach (var headerItems in item.firstHeaderItems)
                                {
                                    unAttemptedTagsDNDBucket.randomizedSequenceId = headerItems.sequenceId;
                                    unAttemptedTagsDNDBuckets.Add(unAttemptedTagsDNDBucket);
                                }
                                foreach (var headerItems in item.secondHeaderItems)
                                {
                                    unAttemptedTagsDNDBucket.randomizedSequenceId = headerItems.sequenceId;
                                    unAttemptedTagsDNDBuckets.Add(unAttemptedTagsDNDBucket);
                                }
                                foreach (var headerItems in item.thirdHeaderItems)
                                {
                                    unAttemptedTagsDNDBucket.randomizedSequenceId = headerItems.sequenceId;
                                    unAttemptedTagsDNDBuckets.Add(unAttemptedTagsDNDBucket);
                                }
                                foreach (var headerItems in item.fourthHeaderItems)
                                {
                                    unAttemptedTagsDNDBucket.randomizedSequenceId = headerItems.sequenceId;
                                    unAttemptedTagsDNDBuckets.Add(unAttemptedTagsDNDBucket);
                                }
                                foreach (var headerItems in item.incorrectHeaderItems)
                                {
                                    unAttemptedTagsDNDBucket.randomizedSequenceId = headerItems.sequenceId;
                                    unAttemptedTagsDNDBuckets.Add(unAttemptedTagsDNDBucket);
                                }

                                item.unAttemptedTagsDNDBucket = unAttemptedTagsDNDBuckets;
                            }
                        }
                    }

                    if (response != null && response.isFinished == true)
                    {
                        response = CommonFunctions.CalculateFinalScore(test, usertest);
                    }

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
                _logger.LogInformation("HttpPatch frontend/response Exception:: " + ex.StackTrace);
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

        #endregion
    }
}
