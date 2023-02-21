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
                string userId = "63b41fc16e17a0e72105d164";//User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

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

        [HttpHead]
        [Route("UserTestcms/test/{token}")]
        public async Task<IActionResult> CheckTestExists(string token)
        {
            try
            {
                string userId = string.Empty;
                if (_hostingEnvironment.IsDevelopment())
                {
                    userId = "63b41fc16e17a0e72105d164";
                }
                else
                {
                    userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;
                }
                var test = await _testsService.GetAsyncByToken(token, userId);
                if (test != null && !string.IsNullOrWhiteSpace(test.Id))
                {
                    return Ok();
                }
                else
                {
                    return NotFound();
                }
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpPost]
        [Route("frontend/response/{token}")]
        public async Task<IActionResult> CreateTest(string token, UserTest test)
        {
            try
            {
                string userId = string.Empty;
                if (_hostingEnvironment.IsDevelopment())
                {
                    userId = "63b41fc16e17a0e72105d164";
                }
                else
                {
                    userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;
                }

                UserTest usertest = await _testsService.GetUserTestAsyncByToken(token, userId);

                if (test != null && test.token != null)
                {
                    if (test.questions != null && test.questions.Count > 0)
                    {
                        foreach (var item in test.questions)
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

                    var testID = await _testsService.UpsertUserTestAsync(test);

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

        [HttpPut]
        [Route("UserTestcms/test")]
        public async Task<IActionResult> UpdateTest(Test test)
        {
            try
            {
                if (test != null && test.token != null)
                {
                    if (test.questions != null && test.questions.Count > 0)
                    {
                        foreach (var item in test.questions)
                        {
                            if (string.IsNullOrWhiteSpace(item.Id))
                            {
                                item.Id = Guid.NewGuid().ToString();
                            }
                        }
                    }

                    string userId = string.Empty;
                    if (_hostingEnvironment.IsDevelopment())
                    {
                        userId = "63b41fc16e17a0e72105d164";
                    }
                    else
                    {
                        userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;
                    }
                    test.UserId = userId;
                    var testID = await _testsService.UpsertTestAsync(test);

                    test = await _testsService.GetAsyncByToken(test.token, userId);

                    string folderPath = Path.Combine(projectRootFolder.ToString(), ConfigFile.AudioRootFolder, testID);

                    _audioFileProcessor.DeleteDirectory(folderPath);

                    _audioFileProcessor.ProccessQuestions(test.questions, testID);

                    return Ok(new
                    {
                        token = test.token,
                        status_code = "UPDATE_TEST_PASSED"
                    });
                }

                return Ok(new
                {

                    status_code = "UPDATE_TEST_FAILED"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpPatch]
        [Route("UserTestcms/test/{token}")]
        public async Task<IActionResult> UpdateTestFields(Test test, string token)
        {
            try
            {
                if (test != null)
                {
                    //if (test != null && test.questions != null && test.questions.Count > 0)
                    //{
                    //    foreach (var item in test.questions)
                    //    {
                    //        item.Id = Guid.NewGuid().ToString();
                    //    }
                    //}

                    await _testsService.UpdateTestQuestion(test, token);
                    string userId = string.Empty;
                    if (_hostingEnvironment.IsDevelopment())
                    {
                        userId = "63b41fc16e17a0e72105d164";
                    }
                    else
                    {
                        userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;
                    }
                    var newTest = await _testsService.GetAsyncByToken(test.token, userId);

                    if (newTest != null && newTest.questions != null && newTest.questions.Count > 0)
                    {
                        string folderPath = Path.Combine(projectRootFolder.ToString(), ConfigFile.AudioRootFolder, newTest.Id);

                        _audioFileProcessor.DeleteDirectory(folderPath);
                    }
                    _audioFileProcessor.ProccessQuestions(newTest.questions, newTest.Id);
                    return Ok(new
                    {
                        token = token,
                        status_code = "UPDATE_TEST_PATCH_PASSED"
                    });
                }
                else
                {
                    return Ok(new
                    {
                        token = token,
                        status_code = "UPDATE_TEST_PATCH_FAILED"
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpPost]
        [Route("UserTestcms/test/clone/{token}")]
        public async Task<IActionResult> CloneTest(string token, string testName, string testToken)
        {
            try
            {
                string userId = string.Empty;
                if (_hostingEnvironment.IsDevelopment())
                {
                    userId = "63b41fc16e17a0e72105d164";
                }
                else
                {
                    userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;
                }

                Test test = await _testsService.GetAsyncByToken(token, userId);

                Test existingCloneTest = await _testsService.GetAsyncByToken(testToken, userId);
                if (existingCloneTest != null && !string.IsNullOrWhiteSpace(existingCloneTest.Id))
                {
                    return Conflict(new
                    {
                        message = "Test alraedy exists with same token",
                        status = "TEST_CLONE_FAILED"
                    });
                }
                if (test != null)
                {
                    if (test.questions != null && test.questions.Count > 0)
                    {
                        foreach (var item in test.questions)
                        {
                            item.Id = Guid.NewGuid().ToString();
                        }
                    }
                    test.Id = null;
                    test.token = testToken;
                    test.name = testName;
                    var testID = await _testsService.UpsertTestAsync(test);

                    test = await _testsService.GetAsyncByToken(testToken, userId);

                    string folderPath = Path.Combine(projectRootFolder.ToString(), ConfigFile.AudioRootFolder, testID);

                    _audioFileProcessor.DeleteDirectory(folderPath);

                    _audioFileProcessor.ProccessQuestions(test.questions, testID);

                    return Ok(new
                    {
                        token = test.token,
                        status_code = "CLONE_TEST_SUCCESS"
                    });
                }
                else
                {
                    return BadRequest(new
                    {
                        token = token,
                        status_code = "CLONE_TEST_FAILED"
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpPost]
        [Route("UserTestcms/test/batch/clone/{token}")]
        public async Task<IActionResult> BatchCloneTest(string token, string titleCaption, string yearCaption, string classCaption, string blockCaption, string testTokenPrefix, int copiedTestTokenPrefixPoint)
        {
            try
            {


                string userId = string.Empty;
                if (_hostingEnvironment.IsDevelopment())
                {
                    userId = "63b41fc16e17a0e72105d164";
                }
                else
                {
                    userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;
                }
                string tokenPrefix = token.Substring(0, copiedTestTokenPrefixPoint);
                List<Test> lstTest = await _testsService.GetAsyncBatchCloneTests(tokenPrefix, userId);

                List<string> lstTokens = new List<string>();

                if (lstTest != null && lstTest.Count > 0)
                {
                    foreach (var test in lstTest)
                    {
                        var props = Helper.SplitTestName(test.name);
                        var newName = test.name;
                        if ((char.IsDigit(test.token[test.token.Length - 1]) && string.Concat(test.token.Where(char.IsNumber)).Length == 3) && (props != null && props.ClassStr != null && props.YearStr != null && props.BlockStr != null) &&

                            string.Concat(test.token.Where(char.IsNumber)) == string.Concat(props.YearStr.Where(char.IsNumber)) + string.Concat(props.ClassStr.Where(char.IsNumber)) + string.Concat(props.BlockStr.Where(char.IsNumber))
                            )
                        {
                            newName = titleCaption + " " + yearCaption + " " + string.Concat(props.YearStr.Where(char.IsNumber)) + " " + classCaption + " " + string.Concat(props.ClassStr.Where(char.IsNumber)) + " " + blockCaption + " " + string.Concat(props.BlockStr.Where(char.IsNumber));
                        }

                        if (test.questions != null && test.questions.Count > 0)
                        {
                            foreach (var item in test.questions)
                            {
                                if (string.IsNullOrWhiteSpace(item.Id))
                                {
                                    item.Id = Guid.NewGuid().ToString();
                                }
                            }
                        }
                        test.UserId = userId;
                        test.token = test.token.Replace(tokenPrefix, testTokenPrefix);
                        test.name = newName;

                        var testID = await _testsService.UpsertTestAsync(test);

                        lstTokens.Add(test.token.Replace(tokenPrefix, testTokenPrefix));

                        var newtest = await _testsService.GetAsyncByToken(test.token, userId);

                        string folderPath = Path.Combine(projectRootFolder.ToString(), ConfigFile.AudioRootFolder, testID);

                        _audioFileProcessor.DeleteDirectory(folderPath);

                        _audioFileProcessor.ProccessQuestions(test.questions, testID);
                    }
                }
                if (lstTokens != null && lstTokens.Count > 0)
                {
                    var tokensss = string.Join(",", lstTokens);
                    return Ok(new
                    {
                        token = tokensss,
                        total = lstTokens.Count,
                        status_code = "CLONE_BATCH_TEST_SUCCESS"
                    });
                }
                else
                {
                    return Ok(new
                    {
                        status_code = "CLONE_BATCH_TEST_FAILED",
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpDelete]
        [Route("UserTestcms/test/{token}")]
        public async Task<IActionResult> DeleteTest(string token)
        {
            try
            {
                string userId = string.Empty;
                if (_hostingEnvironment.IsDevelopment())
                {
                    userId = "63b41fc16e17a0e72105d164";
                }
                else
                {
                    userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;
                }
                var test = await _testsService.GetAsyncByToken(token, userId);

                await _testsService.RemoveAsync(token);

                if (test != null && test.questions != null && test.questions.Count > 0)
                {
                    foreach (var item in test.questions)
                    {
                        string folderPath = Path.Combine(projectRootFolder.ToString(), ConfigFile.AudioRootFolder, item.Id);

                        System.IO.DirectoryInfo di = new DirectoryInfo(folderPath);
                        if (di.Exists)
                        {
                            foreach (FileInfo file in di.GetFiles())
                            {
                                file.Delete();
                            }
                            foreach (DirectoryInfo dir in di.GetDirectories())
                            {
                                dir.Delete(true);
                            }

                            Directory.Delete(folderPath);
                        }
                    }
                }
                return Ok();
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        /*
        [HttpPost]
        public void PlaySoud(string? base64String)
        {
            try
            {
                string filename = @"C:\Users\Zafarullah\Downloads\Music\HomeTwitter.mp3";
                string tmp = "";

                if (System.IO.File.Exists(filename))
                {
                    byte[] filebytes = System.IO.File.ReadAllBytes(filename);
                    var path = projectRootFolder;

                    string guidPath = Guid.NewGuid().ToString();
                    string folderPath = Path.Combine(path.ToString(), "Resources", guidPath);
                    if (!Directory.Exists(folderPath))
                    {
                        Directory.CreateDirectory(folderPath);
                    }
                    string resourcesPath = Path.Combine(folderPath, "Ping.wav");

                    System.IO.File.WriteAllBytes(resourcesPath, filebytes);
                }

                //System.IO.File.WriteAllBytes(@"C:\Wrokspace\EQuiz Workspace\EQuiz\Logs", Convert.FromBase64String(base64String));
            }
            catch (Exception ex)
            {

                throw;
            }

            //byte[] audioBuffer = Convert.FromBase64String(base64String);

            //using (MemoryStream ms = new MemoryStream(audioBuffer))
            //{
            //    //System.Media.SoundPlayer player = new System.Media.SoundPlayer(ms);
            //    //player.Play();
            //}
        }
*/

        #endregion
    }
}
