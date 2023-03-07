using EQuiz.BAL.Services;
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
using System.Data;
using System.Formats.Asn1;
using System.IdentityModel.Tokens.Jwt;
using System.IO;
using System.Net;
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
    public class TestController : ControllerBase
    {
        private readonly TestsService _testsService;
        private readonly ILogger<ParticipantController> _logger;
        [Obsolete]
        private Microsoft.AspNetCore.Hosting.IHostingEnvironment _hostingEnvironment;
        private string projectRootFolder;

        private readonly AudioFilesProcessor _audioFileProcessor;

        [Obsolete]
        public TestController(TestsService testsService, ILogger<ParticipantController> logger, Microsoft.AspNetCore.Hosting.IHostingEnvironment hostingEnvironment, AudioFilesProcessor audioFileProcessor)
        {
            _testsService = testsService;
            _logger = logger;
            _hostingEnvironment = hostingEnvironment;
            projectRootFolder = hostingEnvironment.ContentRootPath;
            _audioFileProcessor = audioFileProcessor;
        }

        #region Test

        [HttpGet]
        [Route("cms/test")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> GetAllTest()
        {
            try
            {
                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                var tests = await _testsService.GetAsyncByUser(userId);
                if (tests != null && tests.Count > 0)
                {
                    List<TestViewModel> testList = new List<TestViewModel>();
                    foreach (var item in tests)
                    {
                        var test = new TestViewModel();
                        test.name = item.name;
                        test.token = item.token;
                        test.lastModifiedDate = item.lastModifiedDate;
                        testList.Add(test);
                    }
                    return Ok(new
                    {
                        status = "FETCH_MULTIPLE_TESTS_BRIEF_SUCCESS",
                        tests = testList
                    });
                }
                else
                {
                    return Ok(new
                    {
                        message = "NO TEST EXISTS IN DATABASE",
                        status = "FETCH_MULTIPLE_TESTS_BRIEF_FAILED"
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpGet]
        [Route("cms/test/{token}")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> GetTestDetails(string token)
        {
            try
            {
                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                var test = await _testsService.GetAsyncByToken(token, userId);
                if (test != null)
                {
                    return Ok(new
                    {
                        test = test,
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
        [Route("cms/test/{token}")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> CheckTestExists(string token)
        {
            try
            {
                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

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
        [Route("cms/test")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> CreateTest(Test test)
        {
            try
            {
                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                if (test != null && test.token != null)
                {
                    if (test.questions != null && test.questions.Count > 0)
                    {
                        //int seqID = 1;
                        foreach (var item in test.questions)
                        {
                            if (string.IsNullOrWhiteSpace(item.Id))
                            {
                                item.Id = Guid.NewGuid().ToString();

                                //item.sequenceId = seqID++;

                                //if (item.wordItem != null)
                                //{
                                //    item.wordItem.sequenceId = 1;
                                //}

                                //if (item.wordItems != null)
                                //{
                                //    item.wordItems.sequenceId = 1;
                                //}

                                //if (item.pairs != null && item.pairs.Count > 0)
                                //{
                                //    int pSeqID = 1;
                                //    foreach (var pair in item.pairs)
                                //    {
                                //        pair.sequenceId = pSeqID++;
                                //    }
                                //}

                                //if (item.sourceItem != null)
                                //{
                                //    item.sourceItem.sequenceId = 1;
                                //}

                                //if (item.targetItems != null && item.targetItems.Count > 0)
                                //{
                                //    int pSeqID = 1;
                                //    foreach (var targetItem in item.targetItems)
                                //    {
                                //        targetItem.sequenceId = pSeqID++;
                                //    }
                                //}

                                //if (item.firstHeader != null)
                                //{
                                //    item.firstHeader.sequenceId = 1;
                                //}

                                //if (item.secondHeader != null)
                                //{
                                //    item.secondHeader.sequenceId = 1;
                                //}
                                //if (item.thirdHeader != null)
                                //{
                                //    item.thirdHeader.sequenceId = 1;
                                //}
                                //if (item.fourthHeader != null)
                                //{
                                //    item.fourthHeader.sequenceId = 1;
                                //}

                                //if (item.firstHeaderItems != null && item.firstHeaderItems.Count > 0)
                                //{
                                //    int hSeqID = 1;
                                //    foreach (var headerItem in item.firstHeaderItems)
                                //    {
                                //        headerItem.sequenceId = hSeqID++;
                                //    }
                                //}
                                //if (item.secondHeaderItems != null && item.secondHeaderItems.Count > 0)
                                //{
                                //    int hSeqID = 1;
                                //    foreach (var headerItem in item.secondHeaderItems)
                                //    {
                                //        headerItem.sequenceId = hSeqID++;
                                //    }
                                //}
                                //if (item.thirdHeaderItems != null && item.thirdHeaderItems.Count > 0)
                                //{
                                //    int hSeqID = 1;
                                //    foreach (var headerItem in item.thirdHeaderItems)
                                //    {
                                //        headerItem.sequenceId = hSeqID++;
                                //    }
                                //}
                                //if (item.fourthHeaderItems != null && item.fourthHeaderItems.Count > 0)
                                //{
                                //    int hSeqID = 1;
                                //    foreach (var headerItem in item.fourthHeaderItems)
                                //    {
                                //        headerItem.sequenceId = hSeqID++;
                                //    }
                                //}
                                //if (item.incorrectHeaderItems != null && item.incorrectHeaderItems.Count > 0)
                                //{
                                //    int hSeqID = 1;
                                //    foreach (var headerItem in item.incorrectHeaderItems)
                                //    {
                                //        headerItem.sequenceId = hSeqID++;
                                //    }
                                //}
                            }
                        }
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
                        status_code = "CREATE_TEST_SUCCESS"
                    });
                }
                else
                {
                    return Ok(new
                    {
                        token = test.token,
                        status_code = "CREATE_TEST_FAILED"
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpPut]
        [Route("cms/test")]
        [Authorize(Roles = "Administrator,Teacher")]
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

                    string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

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
        [Route("cms/test/{token}")]
        [Authorize(Roles = "Administrator,Teacher")]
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
                    string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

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
        [Route("cms/test/clone/{token}")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> CloneTest(string token, string testName, string testToken)
        {
            try
            {
                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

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
        [Route("cms/test/batch/clone/{token}")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> BatchCloneTest(string token, string titleCaption, string yearCaption, string classCaption, string blockCaption, string testTokenPrefix, int copiedTestTokenPrefixPoint)
        {
            try
            {


                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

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
        [Route("cms/test/{token}")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> DeleteTest(string token)
        {
            try
            {
                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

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

        //cms/test/result
        [HttpDelete]
        [Route("cms/test/result/{token}")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> GetTestResult(string token)
        {
            try
            {
                string userId = string.Empty;
                if (_hostingEnvironment.IsDevelopment())
                {
                    userId = "63b3d02cb851929dd5fe0915";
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
