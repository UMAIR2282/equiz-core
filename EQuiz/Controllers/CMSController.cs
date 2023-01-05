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
        //[Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> GetAllTest()
        {
            var tests = await _testsService.GetAsync();



            return Ok(new
            {
                status = "",
                testsList = tests
            });
        }

        [HttpPost]
        [Route("cms/test")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> CreateTest(Test test)
        {
            if (test != null && test.questions != null && test.questions.Count > 0)
            {
                foreach (var item in test.questions)
                {
                    item.Id = Guid.NewGuid().ToString();//Helper.RandomIdString(24);
                   
                    if (item.wordItem != null && !string.IsNullOrWhiteSpace(item.wordItem.audioClip))
                    {
                        _audioFileProcessor.ConvertBase64ToFile(item.Id.ToString(), item.wordItem.fileName, item.wordItem.audioClip);
                    }
                    if (item.wordItems != null && !string.IsNullOrWhiteSpace(item.wordItems.audioClip))
                    {
                        _audioFileProcessor.ConvertBase64ToFile(item.Id.ToString(), item.wordItems.fileName, item.wordItems.audioClip);
                    }

                    if(item.pairs!=null && item.pairs.Count > 0)
                    {
                        foreach (var pairItem in item.pairs)
                        {
                            if (!string.IsNullOrWhiteSpace(pairItem.firstAudioClip))
                            {
                                _audioFileProcessor.ConvertBase64ToFile(item.Id.ToString(), pairItem.firstFileName, pairItem.firstAudioClip);
                            }
                            if (!string.IsNullOrWhiteSpace(pairItem.secondAudioClip))
                            {
                                _audioFileProcessor.ConvertBase64ToFile(item.Id.ToString(), pairItem.secondFileName, pairItem.secondAudioClip);
                            }
                        }
                    }

                    if (item.sourceItem != null && !string.IsNullOrWhiteSpace(item.sourceItem.audioClip))
                    {
                        _audioFileProcessor.ConvertBase64ToFile(item.Id.ToString(), item.sourceItem.fileName, item.sourceItem.audioClip);
                    }

                    if (item.targetItems != null && item.targetItems.Count > 0)
                    {
                        foreach (var targetItem in item.targetItems)
                        {
                            if (!string.IsNullOrWhiteSpace(targetItem.audioClip))
                            {
                                _audioFileProcessor.ConvertBase64ToFile(item.Id.ToString(), targetItem.fileName, targetItem.audioClip);
                            }
                        }
                    }

                    if (item.firstHeader != null && !string.IsNullOrWhiteSpace(item.firstHeader.audioClip))
                    {
                        _audioFileProcessor.ConvertBase64ToFile(item.Id.ToString(), item.firstHeader.fileName, item.firstHeader.audioClip);
                    }

                    if (item.secondHeader != null && !string.IsNullOrWhiteSpace(item.secondHeader.audioClip))
                    {
                        _audioFileProcessor.ConvertBase64ToFile(item.Id.ToString(), item.secondHeader.fileName, item.secondHeader.audioClip);
                    }

                    if (item.thirdHeader != null && !string.IsNullOrWhiteSpace(item.thirdHeader.audioClip))
                    {
                        _audioFileProcessor.ConvertBase64ToFile(item.Id.ToString(), item.thirdHeader.fileName, item.thirdHeader.audioClip);
                    }

                    if (item.fourthHeader != null && !string.IsNullOrWhiteSpace(item.fourthHeader.audioClip))
                    {
                        _audioFileProcessor.ConvertBase64ToFile(item.Id.ToString(), item.fourthHeader.fileName, item.fourthHeader.audioClip);
                    }

                    if (item.firstHeaderItems != null && item.firstHeaderItems.Count > 0)
                    {
                        foreach (var firstHeaderItem in item.firstHeaderItems)
                        {
                            if (!string.IsNullOrWhiteSpace(firstHeaderItem.audioClip))
                            {
                                _audioFileProcessor.ConvertBase64ToFile(item.Id.ToString(), firstHeaderItem.fileName, firstHeaderItem.audioClip);
                            }
                        }
                    }

                    if (item.secondHeaderItems != null && item.secondHeaderItems.Count > 0)
                    {
                        foreach (var secondHeaderItem in item.secondHeaderItems)
                        {
                            if (!string.IsNullOrWhiteSpace(secondHeaderItem.audioClip))
                            {
                                _audioFileProcessor.ConvertBase64ToFile(item.Id.ToString(), secondHeaderItem.fileName, secondHeaderItem.audioClip);
                            }
                        }
                    }

                    if (item.thirdHeaderItems != null && item.thirdHeaderItems.Count > 0)
                    {
                        foreach (var thirdHeaderItem in item.thirdHeaderItems)
                        {
                            if (!string.IsNullOrWhiteSpace(thirdHeaderItem.audioClip))
                            {
                                _audioFileProcessor.ConvertBase64ToFile(item.Id.ToString(), thirdHeaderItem.fileName, thirdHeaderItem.audioClip);
                            }
                        }
                    }

                    if (item.fourthHeaderItems != null && item.fourthHeaderItems.Count > 0)
                    {
                        foreach (var fourthHeaderItem in item.fourthHeaderItems)
                        {
                            if (!string.IsNullOrWhiteSpace(fourthHeaderItem.audioClip))
                            {
                                _audioFileProcessor.ConvertBase64ToFile(item.Id.ToString(), fourthHeaderItem.fileName, fourthHeaderItem.audioClip);
                            }
                        }
                    }

                    if (item.incorrectHeaderItems != null && item.incorrectHeaderItems.Count > 0)
                    {
                        foreach (var incorrectHeaderItem in item.incorrectHeaderItems)
                        {
                            if (!string.IsNullOrWhiteSpace(incorrectHeaderItem.audioClip))
                            {
                                _audioFileProcessor.ConvertBase64ToFile(item.Id.ToString(), incorrectHeaderItem.fileName, incorrectHeaderItem.audioClip);
                            }
                        }
                    }
                }
            }
            await _testsService.CreateAsync(test);
            return Ok(new
            {
                status = ""
            });
        }

        [HttpPost]
        //[Route("cms/audiotofile")]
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
