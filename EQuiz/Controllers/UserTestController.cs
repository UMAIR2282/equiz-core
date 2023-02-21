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
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Microsoft.VisualBasic;
using Serilog.Parsing;
using System;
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
        public async Task<IActionResult> GetTestDetails(string token)
        {
            try
            {
                Test test = new Test();
                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                UserTest usertest = await _testsService.GetUserTestAsyncByToken(token, userId);

                if (usertest == null)
                {
                    test = await _testsService.GetAsyncByToken(token);

                    usertest = new UserTest();

                    CommonHelper.MatchAndMap(test, usertest);
                    if (test != null && test.questions != null && test.questions.Count > 0)
                    {
                        List<UserTestQuestion> userTestQuestions = new List<UserTestQuestion>();
                        foreach (var item in test.questions)
                        {
                            UserTestQuestion userTestQuestion = new UserTestQuestion();
                            CommonHelper.MatchAndMap(item, userTestQuestion);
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
                        var useques = usertest.questions.Select(m => new { Model = m, RandomId = Guid.NewGuid() })
                            .Select(m => m.Model)
                            .ToList();
                        //var aaa=useques.Where(x=>x.answer!=null || x.answers!=null)


                        var lstUserTestQuestion = usertest.questions.Select(m => new { Model = m, RandomId = Guid.NewGuid() })
                            .OrderByDescending(m => m.RandomId)
                            .Select(m => m.Model)
                            .ToList();
                        usertest.questions = lstUserTestQuestion;
                    }
                }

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


        [HttpPost]
        [Route("frontend/response/{token}")]
        public async Task<IActionResult> CreateTest(string token, UserTest response)
        {
            try
            {
                string userId = userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                UserTest usertest = await _testsService.GetUserTestAsyncByToken(token, userId);

                if (response != null && response.token != null)
                {
                    if (response.questions != null && response.questions.Count > 0)
                    {
                        foreach (var item in response.questions)
                        {
                            var question = usertest.questions.Where(x => x.sequenceId == item.sequenceId).FirstOrDefault();
                            if (question != null)
                            {
                                if (item.interfaceTag.ToLower() == "selector")
                                {
                                    if (item.answer == question.wordItem.name)
                                    {
                                        item.gainScore = question.score;
                                    }
                                    else
                                    {
                                        item.gainScore = 0;
                                    }
                                }
                                else if (item.interfaceTag.ToLower() == "gamification")
                                {
                                    var incorrect = item.attemptedChoices != null && item.attemptedChoices.Count > 0 ? item.attemptedChoices.Count : 0;
                                    var sdpia = question.score * (20 / 100);
                                    var score = Math.Max(question.score * (1 - (incorrect * (20 / 100))), 0);
                                    item.gainScore = score;
                                }
                                else if (item.interfaceTag.ToLower() == "rhymification")
                                {
                                    var correctAnsCount = 0;
                                    foreach (var pair in item.pairs)
                                    {
                                        var quesPair = question.pairs.Where(x => x.sequenceId == pair.sequenceId).FirstOrDefault();

                                        var givenanswer = item.answers != null && item.answers.Count > 0 ? item.answers.Where(x => x.randomizedSequenceId == pair.sequenceId).FirstOrDefault() : null;

                                        if (givenanswer != null && quesPair.isRhymed.ToString().ToLower() == givenanswer.chosenAnswer.ToLower())
                                        {
                                            correctAnsCount++;
                                        }
                                    }
                                    var score = question.score * (correctAnsCount / question.pairs.Count);
                                    item.gainScore = score;
                                }
                                else if (item.interfaceTag.ToLower() == "doppler")
                                {
                                    var incorrectAttempt = item.incorrectTagsDNDPlain != null && item.incorrectTagsDNDPlain.Count > 0 ? item.incorrectTagsDNDPlain.Count : 0;
                                    var sdpia = Math.Max(1 / (item.targetItems != null && item.targetItems.Count > 0 ? item.targetItems.Count : 0), 0.20);
                                    var score = Math.Max(question.score * (1 - (incorrectAttempt * sdpia)), 0);
                                    question.gainScore = score;
                                }
                                else if (item.interfaceTag.ToLower() == "buckets")
                                {
                                    var totalAnswers = (item.firstHeaderItems != null && item.firstHeaderItems.Count > 0 ? item.firstHeaderItems.Count : 0) + (item.secondHeaderItems != null && item.secondHeaderItems.Count > 0 ? item.secondHeaderItems.Count : 0) + (item.thirdHeaderItems != null && item.thirdHeaderItems.Count > 0 ? item.thirdHeaderItems.Count : 0) + (item.fourthHeaderItems != null && item.fourthHeaderItems.Count > 0 ? item.fourthHeaderItems.Count : 0);

                                    var totalAvailableAnswers = totalAnswers + (item.incorrectHeaderItems != null && item.incorrectHeaderItems.Count > 0 ? item.incorrectHeaderItems.Count : 0);

                                    var totalCorrect = totalAnswers + (item.incorrectHeaderItems != null && item.incorrectHeaderItems.Count > 0 ? item.incorrectHeaderItems.Count : 0) - (item.unAttemptedTagsDNDBucket != null && item.unAttemptedTagsDNDBucket.Count > 0 ? item.unAttemptedTagsDNDBucket.Count : 0);

                                    var sdpia = Math.Max(1 / totalAvailableAnswers, 0.20);

                                    var incorrectAttempts = (item.incorrectTagsDNDPlain != null && item.incorrectTagsDNDPlain.Count > 0 ? item.incorrectTagsDNDPlain.Count : 0);

                                    var finalscore = Math.Max(question.score * (1 - (incorrectAttempts * sdpia)), 0);
                                    var Score = finalscore * (totalCorrect / totalAnswers);
                                    item.gainScore = Score;
                                }
                            }
                        }
                    }

                    var testID = await _testsService.UpsertUserTestAsync(response);

                    return Ok(new
                    {
                        serverDateTime = DateTime.UtcNow,
                        status_code = "FRONTEND_CREATE_RESPONSE_SUCCESS"
                    });
                }
                else
                {
                    return Ok(new
                    {
                        serverDateTime = DateTime.UtcNow,
                        status_code = "FRONTEND_CREATE_RESPONSE_FAILED"
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }
        #endregion
    }
}
