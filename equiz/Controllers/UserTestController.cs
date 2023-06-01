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
using DocumentFormat.OpenXml.EMMA;
using Extensions;

namespace EQuiz.Controllers
{
    [Route("api")]
    [ApiController]
    public class UserTestController : ControllerBase
    {
        private const int _precision = 2;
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
                    List<FrontEndQuestionDTO> lstTestQuestions = new List<FrontEndQuestionDTO>();
                    foreach (var item in usertest.questions)
                    {
                        FrontEndQuestionDTO testQuestion = new FrontEndQuestionDTO();
                        CommonFunctions.MatchAndMap(item, testQuestion);
                        lstTestQuestions.Add(testQuestion);
                    }

                    return Ok(new FrontEndTestDetailDto
                    {
                        test = new TestDetail { additionalDetails = usertest.additionalDetails, name = usertest.name, token = usertest.token, questions = lstTestQuestions },
                        serverDateTime = DateTime.UtcNow.ToString("o"),
                        status_code = Resources.Resources.FrontendTestGetSuccessCode
                    });
                }
                else
                {
                    return NotFound(new FrontEndTestDetailDto
                    {
                        status_code = Resources.Resources.FrontendTestGetFailureCode,
                        serverDateTime = DateTime.UtcNow.ToString("o")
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
                    List<FrontEndResponseQuestion> lstFrontEndResponseQuestions = new List<FrontEndResponseQuestion>();

                    if (usertest.questions != null && usertest.questions.Count > 0)
                    {
                        foreach (var item in usertest.questions.Where(x => x.hasUpdated == true))
                        {
                            FrontEndResponseQuestion frontEndResponseQuestion = new FrontEndResponseQuestion();
                            CommonFunctions.MatchAndMap(item, frontEndResponseQuestion);
                            decimal? score = item.gainScore;
                            frontEndResponseQuestion.score = score.HasValue ? Math.Round(score.GetValueOrDefault(), _precision) : score;
                            lstFrontEndResponseQuestions.Add(frontEndResponseQuestion);
                        }
                    }

                    return Ok(new UserTestDetailDto
                    {
                        serverDateTime = DateTime.UtcNow.ToString("o"),
                        response = new
                        {
                            creationDate = usertest.createdDate,
                            isFinished = usertest.isFinished,
                            questionResponses = lstFrontEndResponseQuestions
                        },
                        status_code = Resources.Resources.FrontendResponseGetSuccessCode
                    });
                }
                else
                {
                    return NotFound(new UserTestDetailDto
                    {
                        status_code = Resources.Resources.FrontendResponseGetFailureCode,
                        serverDateTime = DateTime.UtcNow.ToString("o")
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
            UserTest usertest = await _testsService.GetUserTestAsyncByToken(token, userId);
            Test test = await _testsService.GetAsyncByToken(token);

            if (usertest == null)
            {
                usertest = new UserTest();

                CommonFunctions.MatchAndMap(test, usertest);
                if (test != null && test.questions != null && test.questions.Count > 0)
                {
                    List<UserTestQuestion> userTestQuestions = new List<UserTestQuestion>();
                    foreach (var item in test.questions)
                    {
                        var question = CommonFunctions.RemoveAduoClipFromQuestion(item);
                        UserTestQuestion userTestQuestion = new UserTestQuestion();
                        CommonFunctions.MatchAndMap(question, userTestQuestion);
                        userTestQuestions.Add(userTestQuestion);
                    }
                    usertest.questions = userTestQuestions;

                    usertest.UserId = userId;
                    usertest.TestId = test.Id;
                    usertest.Id = null;
                    usertest.lastModifiedDate = DateTime.UtcNow;
                    usertest.createdDate = DateTime.UtcNow;

                    var testId = await _testsService.UpsertUserTestAsync(usertest);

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
                        foreach (var item in unAnsweredQuestions?.Where(x => x.interfaceTag == InterfaceTags.Rhymification) ?? new List<UserTestQuestion>())
                        {
                            var respSeqIds = item.answers?.Select(a => a.randomizedSequenceId).ToList() ?? new List<int>();
                            var queSeqIds = item.pairs.Select(p => p.sequenceId).ToList();
                            var remainingSeqIds = queSeqIds.Except(respSeqIds).ToList();

                            if (usertest.additionalDetails.isRandomizeChoices)
                            {
                                remainingSeqIds = remainingSeqIds.Select(m => new { Model = m, RandomId = Guid.NewGuid() })
                                .OrderByDescending(m => m.RandomId)
                                .Select(m => m.Model).ToList();
                            }

                            var finSeqIds = respSeqIds.Concat(remainingSeqIds).ToList();
                            item.pairs = item.pairs.OrderBy(a => finSeqIds.IndexOf(a.sequenceId)).ToList();

                        }

                        foreach (var item in unAnsweredQuestions?.Where(x => x.interfaceTag == InterfaceTags.Doppler) ?? new List<UserTestQuestion>())
                        {
                            var targetItems = item.targetItems?.Select(m => new { Model = m, RandomId = Guid.NewGuid() })
                                .OrderByDescending(m => m.RandomId)
                                .Select(m => m.Model).ToList();

                            item.targetItems = targetItems;
                        }

                        foreach (var item in unAnsweredQuestions?.Where(x => x.interfaceTag == InterfaceTags.Buckets) ?? new List<UserTestQuestion>())
                        {
                            var firstHeaderItems = item.firstHeaderItems?.Select(m => new { Model = m, RandomId = Guid.NewGuid() })
                                .OrderByDescending(m => m.RandomId)
                                .Select(m => m.Model).ToList();
                            item.firstHeaderItems = firstHeaderItems;

                            var secondHeaderItems = item.secondHeaderItems?.Select(m => new { Model = m, RandomId = Guid.NewGuid() })
                                .OrderByDescending(m => m.RandomId)
                                .Select(m => m.Model).ToList();
                            item.secondHeaderItems = secondHeaderItems;

                            var thirdHeaderItems = item.thirdHeaderItems?.Select(m => new { Model = m, RandomId = Guid.NewGuid() })
                                .OrderByDescending(m => m.RandomId)
                                .Select(m => m.Model).ToList();
                            item.thirdHeaderItems = thirdHeaderItems;

                            var fourthHeaderItems = item.fourthHeaderItems?.Select(m => new { Model = m, RandomId = Guid.NewGuid() })
                                .OrderByDescending(m => m.RandomId)
                                .Select(m => m.Model).ToList();
                            item.fourthHeaderItems = fourthHeaderItems;

                            var incorrectHeaderItems = item.incorrectHeaderItems?.Select(m => new { Model = m, RandomId = Guid.NewGuid() })
                                .OrderByDescending(m => m.RandomId)
                                .Select(m => m.Model).ToList();
                            item.incorrectHeaderItems = incorrectHeaderItems;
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
        public async Task<IActionResult> CreateResponse(string token, Root root)
        {
            try
            {

                if (string.IsNullOrWhiteSpace(token))
                {
                    return Ok(new UserTestDetailDto
                    {
                        serverDateTime = DateTime.UtcNow.ToString("o"),
                        message = Resources.Resources.FrontendResponsePostFailureMessage,
                        status_code = Resources.Resources.FrontendResponsePostFailureCode
                    });
                }

                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                UserTest usertest = await _testsService.GetUserTestAsyncByToken(token, userId);

                UserTest response = usertest;

                List<UserTestQuestion> userTestQuestions = response.questions;

                int sequence = 0;
                foreach (var item in root.questionResponses)
                {
                    var question = userTestQuestions.Where(x => x.interfaceTag.ToDescription() == item.interfaceTag && x.sequenceId == item.randomizedSequenceId).FirstOrDefault();
                    if (question != null)
                    {
                        question.randomizedSequenceId = sequence;
                        sequence++;
                        question.hasUpdated = true;

                        if (item.interfaceTag == InterfaceTags.Selector.ToDescription())
                        {
                            question.answer = item.answer;
                        }
                        else if (item.interfaceTag == InterfaceTags.Rhymification.ToDescription())
                        {
                            question.answers = item.answers;
                        }
                        else if (item.interfaceTag == InterfaceTags.Gamification.ToDescription())
                        {
                            question.randomizedLetters = item.randomizedLetters;
                            question.attemptedChoices = item.attemptedChoices;
                            question.answer = item.answer;
                        }
                        else if (item.interfaceTag == InterfaceTags.Doppler.ToDescription())
                        {
                            question.unAttemptedTagsDNDPlain = item.unAttemptedTagsDNDPlain;
                            question.incorrectTagsDNDPlain = item.incorrectTagsDNDPlain;

                            if (item.sourceTags != null)
                            {
                                List<UserSourceTag> userSourceTags = new List<UserSourceTag>();
                                userSourceTags.Add(item.sourceTags);
                                question.sourceTag = userSourceTags;
                            }

                            if (item.targetTags != null)
                            {
                                question.targetTag = item.targetTags;
                            }

                        }
                        else if (item.interfaceTag == InterfaceTags.Buckets.ToDescription())
                        {
                            question.unAttemptedTagsDNDBucket = item.unAttemptedTagsDNDBucket;
                            question.firstHeaderTags = item.firstHeaderTags;
                            question.secondHeaderTags = item.secondHeaderTags;
                            question.thirdHeaderTags = item.thirdHeaderTags;
                            question.fourthHeaderTags = item.fourthHeaderTags;
                            question.incorrectTagsDNDBucket = item.incorrectTagsDNDBucket;

                        }
                    }

                }
                _logger.LogInformation("HttpPost frontend/response Token:: " + token + " ::Response:: " + response);


                if (usertest != null && usertest.questions.Count > 0 && response != null && response.token != null && response.questions != null && response.questions.Count > 0)
                {
                    if (root.isFinished)
                    {
                        response = CommonFunctions.CalculateFinalScore(response);
                        response.finishedOn = DateTime.UtcNow;
                    }

                    var testID = await _testsService.UpsertUserTestAsync(response);
                    usertest = await _testsService.GetUserTestAsyncByToken(token, userId);

                    List<QuestionResponse> questionResponses = new List<QuestionResponse>();

                    if (root != null && root.questionResponses != null && root.questionResponses.Count > 0)
                    {
                        foreach (var item in root.questionResponses)
                        {
                            decimal? score = 0.0M;
                            var ques = usertest.questions.Where(x => x.sequenceId == item.randomizedSequenceId && x.interfaceTag.ToDescription() == item.interfaceTag).FirstOrDefault();
                            if (ques != null)
                            {
                                score = ques.gainScore;
                            }
                            item.score = score.HasValue ? Math.Round(score.GetValueOrDefault(), _precision) : score;
                        }
                        questionResponses = root.questionResponses;
                    }

                    return Ok(new UserTestDetailDto
                    {
                        serverDateTime = DateTime.UtcNow.ToString("o"),
                        response = new
                        {
                            creationDate = response.createdDate,
                            isFinished = response.isFinished,
                            questionResponses = questionResponses
                        },
                        status_code = Resources.Resources.FrontendResponsePostSuccessCode
                    });
                }
                else
                {
                    return Ok(new UserTestDetailDto
                    {
                        serverDateTime = DateTime.UtcNow.ToString("o"),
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

        [HttpPost]
        [Route("UserTestEntpointsTests")]
        [Authorize(Roles = "Participant,Tester")]
        public async Task<IActionResult> CreateResponse(string token, UserTest response)
        {
            try
            {
                _logger.LogInformation("HttpPost frontend/response Token:: " + token + " ::Response:: " + response);
                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                UserTest usertest = await _testsService.GetUserTestAsyncByToken(token, userId);
                response.token = token;

                if (usertest != null && usertest.questions.Count > 0 && response != null && response.token != null && response.questions != null && response.questions.Count > 0)
                {
                    foreach (var item in response.questions)
                    {
                        item.hasUpdated = true;
                    }
                    if (response != null && response.isFinished == true)
                    {
                        response = CommonFunctions.CalculateFinalScore(response);
                        response.finishedOn = DateTime.UtcNow;
                    }

                    var testID = await _testsService.UpsertUserTestAsync(response);
                    usertest = await _testsService.GetUserTestAsyncByToken(token, userId);

                    return Ok(new UserTestDetailDto
                    {
                        serverDateTime = DateTime.UtcNow.ToString("o"),
                        response = usertest,
                        status_code = Resources.Resources.FrontendResponsePostSuccessCode
                    });
                }
                else
                {
                    return Ok(new UserTestDetailDto
                    {
                        serverDateTime = DateTime.UtcNow.ToString("o"),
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
        public async Task<IActionResult> UpdateResponse(string token, Root root)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(token) || root == null)
                {
                    return Ok(new UserTestDetailDto
                    {
                        serverDateTime = DateTime.UtcNow.ToString("o"),
                        message = Resources.Resources.FrontendResponsePutFailureMessage,
                        status_code = Resources.Resources.FrontendResponsePutFailureCode
                    });
                }

                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                UserTest usertest = await _testsService.GetUserTestAsyncByToken(token, userId);

                UserTest response = usertest;
                if (usertest == null)
                {
                    return Ok(new UserTestDetailDto
                    {
                        serverDateTime = DateTime.UtcNow.ToString("o"),
                        message = Resources.Resources.FrontendResponsePutFailureMessage,
                        status_code = Resources.Resources.FrontendResponsePutFailureCode
                    });
                }

                List<UserTestQuestion> userTestQuestions = response.questions;

                int sequence = 0;
                foreach (var item in root.questionResponses)
                {
                    var question = userTestQuestions.Where(x => x.interfaceTag.ToDescription() == item.interfaceTag && x.sequenceId == item.randomizedSequenceId).FirstOrDefault();
                    question.randomizedSequenceId = sequence;
                    sequence++;

                    question.hasUpdated = true;

                    if (item.interfaceTag == InterfaceTags.Selector.ToDescription())
                    {
                        if (!string.IsNullOrWhiteSpace(item.answer))
                        {
                            question.answer = item.answer;
                        }
                    }
                    else if (item.interfaceTag == InterfaceTags.Rhymification.ToDescription())
                    {
                        if (item.answers != null)
                        {
                            question.answers = item.answers;
                        }

                    }
                    else if (item.interfaceTag == InterfaceTags.Gamification.ToDescription())
                    {
                        if (item.randomizedLetters != null)
                        {
                            question.randomizedLetters = item.randomizedLetters;
                        }
                        if (item.attemptedChoices != null)
                        {
                            question.attemptedChoices = item.attemptedChoices;
                        }
                        if (!string.IsNullOrWhiteSpace(item.answer))
                        {
                            question.answer = item.answer;
                        }

                    }
                    else if (item.interfaceTag == InterfaceTags.Doppler.ToDescription())
                    {
                        if (item.unAttemptedTagsDNDPlain != null)
                        {
                            question.unAttemptedTagsDNDPlain = item.unAttemptedTagsDNDPlain;
                        }
                        if (item.incorrectTagsDNDPlain != null)
                        {
                            question.incorrectTagsDNDPlain = item.incorrectTagsDNDPlain;
                        }

                        if (item.sourceTags != null)
                        {
                            List<UserSourceTag> userSourceTags = new List<UserSourceTag>();
                            userSourceTags.Add(item.sourceTags);
                            question.sourceTag = userSourceTags;
                        }

                        if (item.targetTags != null)
                        {
                            question.targetTag = item.targetTags;
                        }

                    }
                    else if (item.interfaceTag == InterfaceTags.Buckets.ToDescription())
                    {
                        if (item.unAttemptedTagsDNDBucket != null)
                        {
                            question.unAttemptedTagsDNDBucket = item.unAttemptedTagsDNDBucket;
                        }
                        if (item.firstHeaderTags != null)
                        {
                            question.firstHeaderTags = item.firstHeaderTags;
                        }
                        if (item.secondHeaderTags != null)
                        {
                            question.secondHeaderTags = item.secondHeaderTags;
                        }
                        if (item.thirdHeaderTags != null)
                        {
                            question.thirdHeaderTags = item.thirdHeaderTags;
                        }
                        if (item.fourthHeaderTags != null)
                        {
                            question.fourthHeaderTags = item.fourthHeaderTags;
                        }
                        if (item.incorrectTagsDNDBucket != null)
                        {
                            question.incorrectTagsDNDBucket = item.incorrectTagsDNDBucket;
                        }
                    }

                }
                _logger.LogInformation("HttpPut frontend/response Token:: " + token + " ::Response:: " + response);

                if (usertest != null && usertest.questions.Count > 0 && response != null && response.token != null && response.questions != null && response.questions.Count > 0)
                {
                    foreach (var item in response.questions)
                    {
                        item.hasUpdated = true;
                    }
                    if (root.isFinished)
                    {
                        response = CommonFunctions.CalculateFinalScore(response);
                        response.finishedOn = DateTime.UtcNow;
                    }
                    var testID = await _testsService.UpsertUserTestAsync(response);
                    usertest = await _testsService.GetUserTestAsyncByToken(token, userId);

                    List<QuestionResponse> questionResponses = new List<QuestionResponse>();
                    if (root != null && root.questionResponses != null && root.questionResponses.Count > 0)
                    {
                        foreach (var item in root.questionResponses)
                        {
                            decimal? score = 0;
                            var ques = usertest.questions.Where(x => x.sequenceId == item.randomizedSequenceId && x.interfaceTag.ToDescription() == item.interfaceTag).FirstOrDefault();
                            if (ques != null)
                            {
                                score = ques.gainScore;
                            }
                            item.score = score.HasValue ? Math.Round(score.GetValueOrDefault(), _precision) : score; ;
                        }
                        questionResponses = root.questionResponses;
                    }

                    return Ok(new UserTestDetailDto
                    {
                        serverDateTime = DateTime.UtcNow.ToString("o"),
                        response = new
                        {
                            creationDate = response.createdDate,
                            isFinished = response.isFinished,
                            questionResponses = questionResponses
                        },
                        status_code = Resources.Resources.FrontendResponsePutSuccessCode
                    });
                }
                else
                {
                    return Ok(new UserTestDetailDto
                    {
                        serverDateTime = DateTime.UtcNow.ToString("o"),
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
        public async Task<IActionResult> UpdateTestFields(Root root, string token)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(token))
                {
                    return Ok(new UserTestDetailDto
                    {
                        token = token,
                        message = Resources.Resources.FrontendResponsePutFailureMessage,
                        status_code = Resources.Resources.FrontendResponsePatchFailureCode
                    });
                }

                if (root != null)
                {
                    _logger.LogInformation("HttpPatch frontend/response Token:: " + token + " ::Questions Response:: " + root);
                    string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                    UserTest usertest = await _testsService.GetUserTestAsyncByToken(token, userId);

                    UserTest response = usertest;

                    List<UserTestQuestion> userTestQuestions = response.questions;

                    int sequence = 0;
                    foreach (var item in root.questionResponses)
                    {
                        var question = userTestQuestions.Where(x => x.interfaceTag.ToDescription() == item.interfaceTag && x.sequenceId == item.randomizedSequenceId).FirstOrDefault();
                        question.randomizedSequenceId = sequence;
                        sequence++;
                        question.hasUpdated = true;

                        if (item.interfaceTag == InterfaceTags.Selector.ToDescription())
                        {
                            if (!string.IsNullOrWhiteSpace(item.answer))
                            {
                                question.answer = item.answer;
                            }
                        }
                        else if (item.interfaceTag == InterfaceTags.Rhymification.ToDescription())
                        {
                            if (item.answers != null)
                            {
                                question.answers = item.answers;
                            }

                        }
                        else if (item.interfaceTag == InterfaceTags.Gamification.ToDescription())
                        {
                            if (item.randomizedLetters != null)
                            {
                                question.randomizedLetters = item.randomizedLetters;
                            }
                            if (item.attemptedChoices != null)
                            {
                                question.attemptedChoices = item.attemptedChoices;
                            }
                            if (!string.IsNullOrWhiteSpace(item.answer))
                            {
                                question.answer = item.answer;
                            }

                        }
                        else if (item.interfaceTag == InterfaceTags.Doppler.ToDescription())
                        {
                            if (item.unAttemptedTagsDNDPlain != null)
                            {
                                question.unAttemptedTagsDNDPlain = item.unAttemptedTagsDNDPlain;
                            }
                            if (item.incorrectTagsDNDPlain != null)
                            {
                                question.incorrectTagsDNDPlain = item.incorrectTagsDNDPlain;
                            }

                            if (item.sourceTags != null)
                            {
                                List<UserSourceTag> userSourceTags = new List<UserSourceTag>();
                                userSourceTags.Add(item.sourceTags);
                                question.sourceTag = userSourceTags;
                            }

                            if (item.targetTags != null)
                            {
                                question.targetTag = item.targetTags;
                            }

                        }
                        else if (item.interfaceTag == InterfaceTags.Buckets.ToDescription())
                        {
                            if (item.unAttemptedTagsDNDBucket != null)
                            {
                                question.unAttemptedTagsDNDBucket = item.unAttemptedTagsDNDBucket;
                            }
                            if (item.firstHeaderTags != null)
                            {
                                question.firstHeaderTags = item.firstHeaderTags;
                            }
                            if (item.secondHeaderTags != null)
                            {
                                question.secondHeaderTags = item.secondHeaderTags;
                            }
                            if (item.thirdHeaderTags != null)
                            {
                                question.thirdHeaderTags = item.thirdHeaderTags;
                            }
                            if (item.fourthHeaderTags != null)
                            {
                                question.fourthHeaderTags = item.fourthHeaderTags;
                            }
                            if (item.incorrectTagsDNDBucket != null)
                            {
                                question.incorrectTagsDNDBucket = item.incorrectTagsDNDBucket;
                            }
                        }

                    }
                    _logger.LogInformation("HttpPatch frontend/response Token:: " + token + " ::Response:: " + response);

                    if ((response != null && response?.isFinished == false && response?.additionalDetails?.deadline?.dateTime != null && response?.additionalDetails?.deadline?.dateTime <= DateTime.Now))
                    {
                        response.isFinished = true;
                        response.finishedOn = DateTime.UtcNow;
                        response.questions = CommonFunctions.QuestionsForceSubmission(response.questions);
                    }

                    if (root != null && root.isFinished == true)
                    {
                        response = CommonFunctions.CalculateFinalScore(response);
                    }

                    if (usertest != null && usertest.questions.Count > 0 && response != null && response.token != null && response.questions != null && response.questions.Count > 0)
                    {
                        await _testsService.UpdateUserTestQuestion(response, token);

                        usertest = await _testsService.GetUserTestAsyncByToken(token, userId);

                        List<QuestionResponse> questionResponses = new List<QuestionResponse>();
                        if (root != null && root.questionResponses != null && root.questionResponses.Count > 0)
                        {
                            foreach (var item in root.questionResponses)
                            {
                                decimal? score = 0;
                                var ques = usertest.questions.Where(x => x.sequenceId == item.randomizedSequenceId && x.interfaceTag.ToDescription() == item.interfaceTag).FirstOrDefault();
                                if (ques != null)
                                {
                                    score = ques.gainScore;
                                }
                                item.score = score.HasValue ? Math.Round(score.GetValueOrDefault(), _precision) : score; ;
                            }
                            questionResponses = root.questionResponses;
                        }

                        return Ok(new UserTestDetailDto
                        {
                            serverDateTime = DateTime.UtcNow.ToString("o"),
                            response = new
                            {
                                creationDate = response.createdDate,
                                isFinished = response.isFinished,
                                questionResponses = questionResponses
                            },
                            status_code = Resources.Resources.FrontendResponsePatchSuccessCode
                        });
                    }
                    else
                    {
                        return Ok(new UserTestDetailDto
                        {
                            serverDateTime = DateTime.UtcNow.ToString("o"),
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
                d.Add(new KeyValuePair<string, List<TestHistoryViewModel>>("completed", lstCompTestHistoryViewModel));
                d.Add(new KeyValuePair<string, List<TestHistoryViewModel>>("inProgress", lstProgressTestHistoryViewModel));
                return Ok(new UserTestDetailDto
                {
                    response = d,
                    message = "Response Data Not Present",
                    status_code = Resources.Resources.FrontendResponseHistoryGetFailureCode
                });
            }

        }

        #endregion
    }
}
