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

namespace EQuiz.Controllers
{
    [Route("api")]
    [ApiController]
    public class CMSController : ControllerBase
    {
        private readonly ParticipantService _participantService;
        private readonly ILogger<CMSController> _logger;


        public CMSController(ParticipantService participantService, ILogger<CMSController> logger)
        {
            _participantService = participantService;
            _logger = logger;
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

        [HttpPost]
        [Route("cms/test")]
        //[Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> CreateTest(Test test)
        {
            return Ok(new
            {
                status = ""
            });
        }

        #endregion
    }
}
