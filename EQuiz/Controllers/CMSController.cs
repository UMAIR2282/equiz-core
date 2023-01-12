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
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using WMPLib;
using static System.Net.Mime.MediaTypeNames;

namespace EQuiz.Controllers
{
    [Route("api")]
    [ApiController]
    public class CMSController : ControllerBase
    {
        private readonly ParticipantService _participantService;
        private readonly TestsService _testsService;
        private readonly ILogger<CMSController> _logger;

        private Microsoft.AspNetCore.Hosting.IHostingEnvironment _hostingEnvironment;
        private string projectRootFolder;

        private readonly AudioFilesProcessor _audioFileProcessor;

        public CMSController(ParticipantService participantService, TestsService testsService, ILogger<CMSController> logger, Microsoft.AspNetCore.Hosting.IHostingEnvironment hostingEnvironment, AudioFilesProcessor audioFileProcessor)
        {
            _participantService = participantService;
            _testsService = testsService;
            _logger = logger;
            _hostingEnvironment = hostingEnvironment;
            projectRootFolder = hostingEnvironment.ContentRootPath;
            _audioFileProcessor = audioFileProcessor;
        }

        #region Participant

        [HttpGet]
        [Route("cms/participant")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> GetAllParticipants()
        {
            try
            {
                var participants = await _participantService.GetAsync();
                if (participants != null)
                {
                    string[] phoneArray = participants.Select(r => r.Identifier.ToString()).ToArray();
                    return Ok(new
                    {
                        status_code = Resources.Resources.CMSParticipantGetSuccessStatusCode,
                        users = string.Join(",", phoneArray),
                        total = participants.Count(),
                    });
                }
                else
                {
                    return NotFound(new
                    {
                        message = Resources.Resources.CMSParticipantGetFailureMessage,
                        status_code = Resources.Resources.CMSParticipantGetFailureStatusCode
                    });
                }
            }
            catch (Exception ex)
            {
                //return BadRequest(new
                //{
                //    message = ex.Message,
                //    status_code = "GET_ALL_PARTICIPANTS_IDENTIFIER_FAILED",
                //});
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpGet]
        [Route("cms/participant/{identifier}")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> GetParticipantByIdentifier(string identifier)
        {
            try
            {
                var participant = await _participantService.GetAsyncByIdentifier(identifier);
                if (participant != null)
                {
                    return NoContent();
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
        [Route("cms/participant")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> CreateParticipant(string identifier)
        {
            try
            {
                var participant = await _participantService.GetAsyncByIdentifier(identifier);
                if (participant != null)
                {
                    return Conflict(new
                    {
                        message = Resources.Resources.CMSParticipantPostAlreadyExistsMessage
                    });
                }
                else
                {
                    Participant newParticipant = new Participant();
                    newParticipant.Identifier = identifier;
                    newParticipant.CreatedDateTime = DateTime.UtcNow;
                    newParticipant.UpdatedDateTime = null;
                    await _participantService.CreateAsync(newParticipant);
                    return Ok(new
                    {
                        status_code = Resources.Resources.CMSParticipantPostSuccessStatusCode
                    });
                }
            }
            catch (Exception ex)
            {
                //return BadRequest(new
                //{
                //    message = ex.Message,
                //    status_code = "USERS_CREATE_WITH_FILE_FAILED",
                //});
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }


        }

        [HttpPost]
        [Route("cms/bulk/participant")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> CreateBulkParticipants(IFormFile pids)
        {
            try
            {
                List<string> existingParticipants = new List<string>();
                List<string> participants = new List<string>();

                var data = pids.CSVToList();

                if (data != null && data.Rows.Count > 0)
                {
                    var rows = data.Rows;
                    foreach (DataRow row in data.Rows)
                    {
                        foreach (DataColumn col in data.Columns)
                        {
                            var datavalue = row[col].ToString();
                            if (!string.IsNullOrEmpty(datavalue))
                            {
                                datavalue = datavalue.Trim().Replace("\\", "").Replace("\"", "");

                                var participant = await _participantService.GetAsyncByIdentifier(datavalue);
                                if (participant != null)
                                {
                                    existingParticipants.Add(datavalue);
                                }
                                else
                                {
                                    Participant newParticipant = new Participant();
                                    newParticipant.Identifier = datavalue;
                                    newParticipant.CreatedDateTime = DateTime.UtcNow;
                                    newParticipant.UpdatedDateTime = null;

                                    await _participantService.CreateAsync(newParticipant);
                                    participants.Add(datavalue);
                                }
                            }
                        }

                    }

                    return Ok(new
                    {
                        status_code = Resources.Resources.CMSBulkParticipantPostSuccessStatusCode,
                        users = string.Join(",", participants),
                        total = participants.Count(),
                        existing_users = string.Join(",", existingParticipants),
                        existing_total = existingParticipants.Count(),
                    });
                }
                return BadRequest(new
                {
                    status_code = Resources.Resources.CMSBulkParticipantPostFailureStatusCode
                });
            }
            catch (Exception ex)
            {
                //return BadRequest(new
                //{
                //    message = ex.Message,
                //    status_code = "USERS_CREATE_WITH_FILE_FAILED",
                //});

                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpPost]
        [Route("cms/bulk/participantString")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> CreateBulkParticipantsFromStrings(string pids)
        {
            try
            {
                List<string> existingParticipants = new List<string>();
                List<string> participants = new List<string>();

                if (pids.Length > 0)
                {
                    foreach (var item in pids.Split(","))
                    {
                        var participant = await _participantService.GetAsyncByIdentifier(item);
                        if (participant != null)
                        {
                            existingParticipants.Add(item);
                        }
                        else
                        {
                            Participant newParticipant = new Participant();
                            newParticipant.Identifier = item;
                            newParticipant.CreatedDateTime = DateTime.UtcNow;
                            newParticipant.UpdatedDateTime = null;

                            await _participantService.CreateAsync(newParticipant);
                            participants.Add(item);
                        }
                    }
                    return Ok(new
                    {
                        status_code = "PARTICIPANT_CREATION_SUCCESS",
                        users = string.Join(",", participants),
                        total = participants.Count(),
                        existing_users = string.Join(",", existingParticipants),
                        existing_total = existingParticipants.Count(),
                    });
                }
                else
                {
                    return BadRequest(new
                    {
                        status_code = "USERS_CREATE_WITH_FILE_FAILED"
                    });
                }

            }
            catch (Exception ex)
            {
                //return BadRequest(new
                //{
                //    message = ex.Message,
                //    status_code = "USERS_CREATE_WITH_FILE_FAILED",
                //});

                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        #endregion


        #region Test

        [HttpGet]
        [Route("cms/test")]
        public async Task<IActionResult> GetAllTest()
        {
            try
            {
                var tests = await _testsService.GetAsync();
                return Ok(new
                {
                    status = "",
                    testsList = tests
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpGet]
        [Route("cms/test{token}")]
        public async Task<IActionResult> GetTestDetails(string token)
        {
            try
            {
                var test = await _testsService.GetAsyncByToken(token);
                return Ok(new
                {
                    test
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpPost]
        [Route("cms/test")]
        public async Task<IActionResult> CreateTest(Test test)
        {
            try
            {
                if (test != null && test.questions != null && test.questions.Count > 0)
                {
                    foreach (var item in test.questions)
                    {
                        if (string.IsNullOrWhiteSpace(item.Id))
                        {
                            item.Id = Guid.NewGuid().ToString();
                        }
                    }
                    var testID = await _testsService.UpsertTestAsync(test);

                    test = await _testsService.GetAsyncByToken(test.token);

                    string folderPath = Path.Combine(projectRootFolder.ToString(), ConfigFile.AudioRootFolder, testID);

                    _audioFileProcessor.DeleteDirectory(folderPath);

                    _audioFileProcessor.ProccessQuestions(test.questions, testID);

                    return Ok(new
                    {
                        token = test.token,
                        status_code = "CREATE_TEST_SUCCESS"
                    });
                }

                return Ok(new
                {
                    token = test.token,
                    status_code = "CREATE_TEST_FAILED"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpPut]
        [Route("cms/test")]
        public async Task<IActionResult> UpdateTest(Test test)
        {
            try
            {
                if (test != null && test.questions != null && test.questions.Count > 0)
                {
                    foreach (var item in test.questions)
                    {
                        if (string.IsNullOrWhiteSpace(item.Id))
                        {
                            item.Id = Guid.NewGuid().ToString();
                        }
                    }
                    var testID = await _testsService.UpsertTestAsync(test);

                    test = await _testsService.GetAsyncByToken(test.token);

                    string folderPath = Path.Combine(projectRootFolder.ToString(), ConfigFile.AudioRootFolder, testID);

                    _audioFileProcessor.DeleteDirectory(folderPath);

                    _audioFileProcessor.ProccessQuestions(test.questions, testID);

                    return Ok(new
                    {
                        token = test.token,
                        status_code = "CREATE_TEST_SUCCESS"
                    });
                }

                return Ok(new
                {
                    token = test.token,
                    status_code = "CREATE_TEST_FAILED"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpPatch]
        [Route("cms/test/{token}")]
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

                    var newTest = await _testsService.GetAsyncByToken(test.token);

                    if (newTest != null && newTest.questions != null && newTest.questions.Count > 0)
                    {
                        string folderPath = Path.Combine(projectRootFolder.ToString(), ConfigFile.AudioRootFolder, newTest.Id);

                        _audioFileProcessor.DeleteDirectory(folderPath);
                    }
                    _audioFileProcessor.ProccessQuestions(newTest.questions, newTest.Id);
                }

                return Ok(new
                {
                    token = token,
                    status_code = "UPDATE_TEST_PATCH_PASSED"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }


        [HttpDelete]
        [Route("cms/test{token}")]
        public async Task<IActionResult> DeleteTest(string token)
        {
            try
            {
                var test = await _testsService.GetAsyncByToken(token);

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

        #endregion
    }
}
