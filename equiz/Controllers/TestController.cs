using DocumentFormat.OpenXml.Office2016.Excel;
using DocumentFormat.OpenXml.Spreadsheet;
using EQuiz.BAL.Services;
using EQuiz.BAL.Utils;
using EQuiz.DAL.Repositories;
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
using System.Transactions;
using static MongoDB.Bson.Serialization.Serializers.SerializerHelper;
using static System.Net.Mime.MediaTypeNames;

namespace EQuiz.Controllers
{
    [Route("api")]
    [ApiController]
    public class TestController : ControllerBase
    {
        private readonly TestsService _testsService;
        private readonly AudioFilesService _audioFilesService;
        private readonly ILogger<TestController> _logger;
        [Obsolete]
        private Microsoft.AspNetCore.Hosting.IHostingEnvironment _hostingEnvironment;
        private string projectRootFolder;

        private readonly AudioFilesProcessor _audioFileProcessor;

        [Obsolete]
        public TestController(TestsService testsService, ILogger<TestController> logger, Microsoft.AspNetCore.Hosting.IHostingEnvironment hostingEnvironment, AudioFilesProcessor audioFileProcessor, AudioFilesService audioFilesService)
        {
            _testsService = testsService;
            _logger = logger;
            _hostingEnvironment = hostingEnvironment;
            projectRootFolder = hostingEnvironment.ContentRootPath;
            _audioFileProcessor = audioFileProcessor;
            _audioFilesService = audioFilesService;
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

                var tests = await _testsService.GetAsyncTestsInfoByUser(userId);
                if (tests != null)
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
                    return Ok(new TestsDto
                    {
                        status_code = Resources.Resources.CMSTestGetSuccessCode,
                        tests = testList
                    });
                }
                else
                {
                    return Ok(new TestsDto
                    {
                        message = Resources.Resources.CMSTestGetFailureMessage,
                        status_code = Resources.Resources.CMSTestGetFailureCode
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
                TestDto testDto = new TestDto();
                CommonFunctions.MatchAndMap(test, testDto);
                if (test != null)
                {
                    return Ok(new TestDetailDto
                    {
                        test = testDto,
                        status_code = Resources.Resources.CMSTestDetailsGetSuccessCode
                    });
                }
                else
                {
                    return NotFound(new TestDetailDto
                    {
                        status_code = Resources.Resources.CMSTestDetailsGetFailureCode,
                        serverDateTime = DateTime.UtcNow.ToString("o")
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

                var test = await _testsService.GetAsyncByToken(token);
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
                var existing = await _testsService.GetAsyncByToken(test?.token);
                if (existing?.Id != null)
                {
                    return Ok(new TestDetailDto
                    {
                        token = existing?.token,
                        message = Resources.Resources.CMSTestAlreadyExistsMessage,
                        status_code = Resources.Resources.CMSTestPostFailureCode
                    });
                }

                if (test != null && test.token != null)
                {
                    _logger.LogInformation("HttpPost cms/test Test Body:: " + test);
                    if (test.questions != null && test.questions.Count > 0)
                    {
                        int seqID = 1;
                        foreach (var item in test.questions)
                        {
                            if (string.IsNullOrWhiteSpace(item.Id))
                            {
                                item.Id = Guid.NewGuid().ToString();
                                if (item.sequenceId == null || item.sequenceId < 1)
                                {
                                    item.sequenceId = seqID;
                                }
                                seqID = seqID++;

                                if (item.wordItem != null)
                                {
                                    item.wordItem.sequenceId = item.wordItem.sequenceId < 1 ? 1 : item.wordItem.sequenceId;
                                }

                                if (item.wordItems != null)
                                {
                                    item.wordItems.sequenceId = item.wordItems.sequenceId < 1 ? 1 : item.wordItems.sequenceId;
                                }

                                if (item.pairs != null && item.pairs.Count > 0)
                                {
                                    int pSeqID = 1;
                                    foreach (var pair in item.pairs)
                                    {
                                        if (pair.sequenceId < 1)
                                        {
                                            pair.sequenceId = pSeqID;
                                        }
                                        pSeqID = pSeqID++;
                                    }
                                }

                                if (item.sourceItem != null)
                                {
                                    item.sourceItem.sequenceId = item.sourceItem.sequenceId < 1 ? 1 : item.sourceItem.sequenceId;
                                }

                                if (item.targetItems != null && item.targetItems.Count > 0)
                                {
                                    int tSeqID = 1;
                                    foreach (var targetItem in item.targetItems)
                                    {
                                        if (targetItem.sequenceId < 1)
                                        {
                                            targetItem.sequenceId = tSeqID;
                                        }
                                        tSeqID = tSeqID++;
                                    }
                                }

                                if (item.firstHeader != null)
                                {
                                    item.firstHeader.sequenceId = item.firstHeader.sequenceId < 1 ? 1 : item.firstHeader.sequenceId;
                                }

                                if (item.secondHeader != null)
                                {
                                    item.secondHeader.sequenceId = item.secondHeader.sequenceId < 1 ? 1 : item.secondHeader.sequenceId;
                                }
                                if (item.thirdHeader != null)
                                {
                                    item.thirdHeader.sequenceId = item.thirdHeader.sequenceId < 1 ? 1 : item.thirdHeader.sequenceId;
                                }
                                if (item.fourthHeader != null)
                                {
                                    item.fourthHeader.sequenceId = item.fourthHeader.sequenceId < 1 ? 1 : item.fourthHeader.sequenceId;
                                }

                                int hSeqID = 1;
                                if (item.firstHeaderItems != null && item.firstHeaderItems.Count > 0)
                                {
                                    hSeqID = 1;
                                    foreach (var headerItem in item.firstHeaderItems)
                                    {
                                        if (headerItem.sequenceId < 1)
                                        {
                                            headerItem.sequenceId = hSeqID;
                                        }
                                        hSeqID = hSeqID++;
                                    }
                                }
                                if (item.secondHeaderItems != null && item.secondHeaderItems.Count > 0)
                                {
                                    hSeqID = 1;
                                    foreach (var headerItem in item.secondHeaderItems)
                                    {
                                        if (headerItem.sequenceId < 1)
                                        {
                                            headerItem.sequenceId = hSeqID;
                                        }
                                        hSeqID = hSeqID++;
                                    }
                                }
                                if (item.thirdHeaderItems != null && item.thirdHeaderItems.Count > 0)
                                {
                                    hSeqID = 1;
                                    foreach (var headerItem in item.thirdHeaderItems)
                                    {
                                        if (headerItem.sequenceId < 1)
                                        {
                                            headerItem.sequenceId = hSeqID;
                                        }
                                        hSeqID = hSeqID++;
                                    }
                                }
                                if (item.fourthHeaderItems != null && item.fourthHeaderItems.Count > 0)
                                {
                                    hSeqID = 1;
                                    foreach (var headerItem in item.fourthHeaderItems)
                                    {
                                        if (headerItem.sequenceId < 1)
                                        {
                                            headerItem.sequenceId = hSeqID;
                                        }
                                        hSeqID = hSeqID++;
                                    }
                                }
                                if (item.incorrectHeaderItems != null && item.incorrectHeaderItems.Count > 0)
                                {
                                    hSeqID = 1;
                                    foreach (var headerItem in item.incorrectHeaderItems)
                                    {
                                        if (headerItem.sequenceId < 1)
                                        {
                                            headerItem.sequenceId = hSeqID;
                                        }
                                        hSeqID = hSeqID++;
                                    }
                                }
                            }
                        }
                    }
                    test.UserId = userId;
                    using (var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
                    {
                        await _audioFileProcessor.AudioFilesToDBAsync(test.questions);

                        var testID = await _testsService.UpsertTestAsync(test);

                        test = await _testsService.GetAsyncByToken(test.token, userId);

                        string folderPath = Path.Combine(projectRootFolder.ToString(), ConfigFile.ResourcesRootFolder, ConfigFile.AudioRootFolder, testID);

                        _audioFileProcessor.DeleteDirectory(folderPath);

                        _audioFileProcessor.ProccessQuestions(test.questions, testID);

                        scope.Complete();
                    }

                    return Ok(new TestDetailDto
                    {
                        token = test.token,
                        status_code = Resources.Resources.CMSTestPostSuccessCode
                    });
                }
                else
                {
                    return Ok(new TestDetailDto
                    {
                        token = test?.token,
                        status_code = Resources.Resources.CMSTestPostFailureCode
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogInformation("HttpPost cms/test Exception:: " + ex.StackTrace);
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }



        [HttpPut]
        [Route("cms/test/{token}")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> UpdateTest(Test test, string token)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(token) && test != null && test.token != null)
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
                    var existing = await _testsService.GetAsyncByToken(test.token);
                    if (existing == null || existing?.Id == null)
                    {
                        return Ok(new TestDetailDto
                        {
                            token = test?.token,
                            message = Resources.Resources.CMSTestNotFoundMessage,
                            status_code = Resources.Resources.CMSTestPutFailureCode
                        });
                    }
                    _logger.LogInformation("HttpPut cms/test Test Body:: " + test);
                    test.UserId = userId;
                    test.token = token ?? test.token;
                    using (var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
                    {
                        var actualtest = await _testsService.GetAsyncByToken(test.token, userId);

                        List<Question> questionList = new List<Question>();
                        foreach (var item in test.questions)
                        {
                            var question = actualtest.questions.Where(x => x.interfaceTag == item.interfaceTag && x.sequenceId == item.sequenceId).FirstOrDefault();
                            if (question != null)
                            {
                                await _audioFilesService.RemoveAsyncByQuestion(question.Id);
                            }
                        }

                        if (test?.questions != null) await _audioFileProcessor.AudioFilesToDBAsync(test.questions);

                        var testID = await _testsService.UpsertTestAsync(test);

                        test = await _testsService.GetAsyncByToken(test.token, userId);

                        string folderPath = Path.Combine(projectRootFolder.ToString(), ConfigFile.ResourcesRootFolder, ConfigFile.AudioRootFolder, test.Id);
                        if (test?.questions != null) _audioFileProcessor.DeleteDirectory(folderPath);

                        if (test?.questions != null) _audioFileProcessor.ProccessQuestions(test?.questions, testID);

                        scope.Complete();
                    }

                    return Ok(new TestDetailDto
                    {
                        token = test.token,
                        status_code = Resources.Resources.CMSTestPutSuccessCode
                    });
                }

                return Ok(new TestDetailDto
                {

                    status_code = Resources.Resources.CMSTestPutFailureCode
                });
            }
            catch (Exception ex)
            {
                _logger.LogInformation("HttpPut cms/test Exception:: " + ex.StackTrace);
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
                if (!string.IsNullOrWhiteSpace(token) && test != null)
                {
                    var userTestsCount = await _testsService.GetUserTestsCount(token);
                    if (userTestsCount > 0)
                    {
                        //UserTestResponseExists
                        return Ok(new TestDetailDto
                        {
                            token = token,
                            status_code = Resources.Resources.UserTestResponseExists
                        });
                    }
                    _logger.LogInformation("HttpPatch cms/test Test Body:: " + test);
                    await _testsService.UpdateTestQuestionFields(test, token);
                    //await _testsService.UpdateTestQuestion(test, token);
                    string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                    var newTest = await _testsService.GetAsyncByToken(test.token, userId);

                    if (newTest == null || newTest?.Id == null)
                    {
                        return Ok(new TestDetailDto
                        {
                            token = test?.token,
                            message = Resources.Resources.CMSTestNotFoundMessage,
                            status_code = Resources.Resources.CMSTestPutFailureCode
                        });
                    }
                    using (var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
                    {
                        if (newTest != null && newTest.questions != null && newTest.questions.Count > 0)
                        {
                            string folderPath = Path.Combine(projectRootFolder.ToString(), ConfigFile.ResourcesRootFolder, ConfigFile.AudioRootFolder, newTest.Id);

                            _audioFileProcessor.DeleteDirectory(folderPath);
                        }
                        _audioFileProcessor.ProccessQuestions(newTest.questions, newTest.Id);
                        scope.Complete();
                    }
                    return Ok(new TestDetailDto
                    {
                        token = token,
                        status_code = Resources.Resources.CMSTestPatchSuccessCode
                    });
                }
                else
                {
                    return Ok(new TestDetailDto
                    {
                        token = token,
                        status_code = Resources.Resources.CMSTestPatchFailureCode
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogInformation("HttpPatch cms/test Exception:: " + ex.StackTrace);
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpPost]
        [Route("cms/test/clone/{token}")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> CloneTest(string token, TestCloneDto testCloneDto)
        {
            try
            {
                string testName = testCloneDto?.testName;
                string testToken = testCloneDto?.testToken;
                _logger.LogInformation("HttpPost cms/test/clone token:: " + token + " ::testName:: " + testName + " ::testToken:: " + testToken);
                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                Test test = await _testsService.GetAsyncByToken(token, userId);

                Test existingCloneTest = await _testsService.GetAsyncByToken(testToken);
                if (existingCloneTest != null && !string.IsNullOrWhiteSpace(existingCloneTest.Id))
                {
                    return Conflict(new TestsDto
                    {
                        message = Resources.Resources.CMSTestClonePostConflictMessage,
                        status_code = Resources.Resources.CMSTestClonePostConflictCode
                    });
                }
                if (test != null)
                {
                    using (var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
                    {
                        if (test.questions != null && test.questions.Count > 0)
                        {
                            foreach (var item in test.questions)
                            {
                                var oldID = item.Id;
                                item.Id = Guid.NewGuid().ToString();
                                await _audioFileProcessor.CloneAudioFilesToDBAsync(item, oldID);
                            }
                        }
                        test.Id = null;
                        test.token = testToken;
                        test.name = testName;
                        var testID = await _testsService.UpsertTestAsync(test);

                        test = await _testsService.GetAsyncByToken(testToken, userId);

                        string folderPath = Path.Combine(projectRootFolder.ToString(), ConfigFile.ResourcesRootFolder, ConfigFile.AudioRootFolder, testID);

                        _audioFileProcessor.DeleteDirectory(folderPath);

                        _audioFileProcessor.ProccessQuestions(test.questions, testID);
                        scope.Complete();
                    }

                    return Ok(new TestDetailDto
                    {
                        token = test.token,
                        status_code = Resources.Resources.CMSTestClonePostSuccessCode
                    });
                }
                else
                {
                    return BadRequest(new TestDetailDto
                    {
                        token = token,
                        status_code = Resources.Resources.CMSTestClonePostFailureCode
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogInformation("HttpPost cms/test/clone Exception:: " + ex.StackTrace);
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpPost]
        [Route("cms/test/batch/clone/{token}")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> BatchCloneTest(string token, TestBatchCloneDto testBatchCloneDto)
        {
            try
            {
                string titleCaption = testBatchCloneDto?.titleCaption;
                string yearCaption = testBatchCloneDto?.yearCaption;
                string classCaption = testBatchCloneDto?.classCaption;
                string blockCaption = testBatchCloneDto?.blockCaption;
                string testTokenPrefix = testBatchCloneDto?.testTokenPrefix;
                int copiedTestTokenPrefixPoint = testBatchCloneDto?.copiedTestTokenPrefixPoint ?? -1;
                _logger.LogInformation("HttpPost cms/test/batch/clone token:: " + token + " ::titleCaption:: " + titleCaption + " ::yearCaption:: " + yearCaption + " ::classCaption:: " + classCaption + " ::blockCaption:: " + blockCaption + " ::testTokenPrefix:: " + testTokenPrefix + " ::copiedTestTokenPrefixPoint:: " + copiedTestTokenPrefixPoint);

                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                string tokenPrefix = token; //token.Substring(0, testTokenPrefix?.Length ?? 0);
                List<Test> lstTest = await _testsService.GetAsyncBatchCloneTests(tokenPrefix, userId);

                List<string> lstTokens = new List<string>();

                if (lstTest != null && lstTest.Count > 0)
                {
                    foreach (var test in lstTest)
                    {
                        var props = Helper.SplitTestName(test.name);
                        var newName = test.name;
                        // We want to make sure it does work when `argument=copiedTestTokenPrefixPoint` is not supplied
                        var remainingToken = copiedTestTokenPrefixPoint < 0 ? string.Concat(test.token.Where(char.IsNumber)) : test.token.Substring(copiedTestTokenPrefixPoint);
                        if ((char.IsDigit(remainingToken[remainingToken.Length - 1]) && string.Concat(remainingToken.Where(char.IsNumber)).Length == 3) && (props != null && props.ClassStr != null && props.YearStr != null && props.BlockStr != null) &&

                            string.Concat(remainingToken.Where(char.IsNumber)) == string.Concat(props.YearStr.Where(char.IsNumber)) + string.Concat(props.ClassStr.Where(char.IsNumber)) + string.Concat(props.BlockStr.Where(char.IsNumber))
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
                                    var oldID = item.Id;
                                    item.Id = Guid.NewGuid().ToString();
                                    await _audioFileProcessor.CloneAudioFilesToDBAsync(item, oldID);
                                }
                            }
                        }
                        test.UserId = userId;
                        test.token = testTokenPrefix + remainingToken; //test.token.Replace(tokenPrefix, testTokenPrefix);
                        test.name = newName;

                        var testID = await _testsService.UpsertTestAsync(test);

                        lstTokens.Add(testTokenPrefix + remainingToken); // test.token.Replace(tokenPrefix, testTokenPrefix);

                        var newtest = await _testsService.GetAsyncByToken(test.token, userId);

                        string folderPath = Path.Combine(projectRootFolder.ToString(), ConfigFile.ResourcesRootFolder, ConfigFile.AudioRootFolder, testID);

                        _audioFileProcessor.DeleteDirectory(folderPath);

                        _audioFileProcessor.ProccessQuestions(test.questions, testID);
                    }
                }
                if (lstTokens != null && lstTokens.Count > 0)
                {
                    var joinedTokens = string.Join(",", lstTokens);
                    return Ok(new TestDetailDto
                    {
                        token = joinedTokens,
                        total = lstTokens.Count,
                        status_code = Resources.Resources.CMSTestBatchCloneSuccessCode
                    });
                }
                else
                {
                    return Ok(new TestDetailDto
                    {
                        status_code = Resources.Resources.CMSTestBatchCloneFailureCode,
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogInformation("HttpPost cms/test/batch/clone Exception:: " + ex.StackTrace);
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
                _logger.LogInformation("HttpDelete cms/test token:: " + token);
                string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;

                var test = await _testsService.GetAsyncByToken(token, userId);

                await _testsService.RemoveAsync(token);

                if (test != null && test.questions != null && test.questions.Count > 0)
                {
                    string testFolderPath = Path.Combine(projectRootFolder.ToString(), ConfigFile.AudioRootFolder, test.Id);

                    System.IO.DirectoryInfo testDI = new DirectoryInfo(testFolderPath);

                    if (testDI.Exists)
                    {
                        foreach (FileInfo file in testDI.GetFiles())
                        {
                            file.Delete();
                        }
                        foreach (DirectoryInfo dir in testDI.GetDirectories())
                        {
                            dir.Delete(true);
                        }

                        Directory.Delete(testFolderPath);
                    }

                }
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogInformation("HttpDelete cms/test Exception:: " + ex.StackTrace);
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        #endregion



    }
}
