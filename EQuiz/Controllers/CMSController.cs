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
using System.IdentityModel.Tokens.Jwt;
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
        private readonly ILogger<AdministratorController> _logger;

        public CMSController(ParticipantService participantService, ILogger<AdministratorController> logger)
        {
            _participantService = participantService;
            _logger = logger;
        }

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
                        status_code = "GET_ALL_PARTICIPANTS_IDENTIFIER",
                        users = string.Join(",", phoneArray),
                        total = participants.Count(),
                    });
                }
                else
                {
                    return NotFound(new
                    {
                        message = "NO_PARTICIPANT_EXISTS",
                        status_code = "GET_ALL_PARTICIPANTS_IDENTIFIER_FAILED"
                    });
                }
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    message = ex.Message,
                    status_code = "GET_ALL_PARTICIPANTS_IDENTIFIER_FAILED",
                });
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
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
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
                        message = "PARTICIPANT_ALREADY_EXISTS_WITH_THIS_IDENTIFIER"
                    });
                }
                else
                {
                    Participant newParticipant = new Participant();
                    newParticipant.Identifier = identifier;

                    await _participantService.CreateAsync(newParticipant);
                    return Ok(new
                    {
                        status_code = "PARTICIPANT_CREATION_SUCCESS"
                    });
                }
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    message = ex.Message,
                    status_code = "USERS_CREATE_WITH_FILE_FAILED",
                });
            }


        }

        [HttpPost]
        [Route("cms/bulk/participant")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> CreateBulkParticipants(string pids)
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
                return BadRequest(new
                {
                    message = ex.Message,
                    status_code = "USERS_CREATE_WITH_FILE_FAILED",
                });
            }
        }
    }
}
