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
using static System.Net.Mime.MediaTypeNames;

namespace EQuiz.Controllers
{
    [Route("api")]
    [ApiController]
    public class QuestionModeController : ControllerBase
    {
        private readonly QuestionModesService _QuestionModeService;
        private readonly TestsService _testsService;
        private readonly ILogger<QuestionModeController> _logger;

        [Obsolete]
        private Microsoft.AspNetCore.Hosting.IHostingEnvironment _hostingEnvironment;

        [Obsolete]
        public QuestionModeController(QuestionModesService QuestionModeService, TestsService testsService, ILogger<QuestionModeController> logger, Microsoft.AspNetCore.Hosting.IHostingEnvironment hostingEnvironment, AudioFilesProcessor audioFileProcessor)
        {
            _QuestionModeService = QuestionModeService;
            _testsService = testsService;
            _logger = logger;
            _hostingEnvironment = hostingEnvironment;
        }

        [HttpGet]
        [Route("interface")]
        [Authorize(Roles = "Administrator,Teacher,Participant,Tester")]
        public async Task<IActionResult> GetAllQuestionModes()
        {
            try
            {
                var QuestionModes = await _QuestionModeService.GetAsync();
                if (QuestionModes != null)
                {
                    return Ok(QuestionModes);
                }
                else
                {
                    return NotFound(new StatusMessageDto
                    {
                        status_code = Resources.Resources.NotFoundStatusCode,
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        
        [HttpPost]
        [Route("cms/questionmode")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> CreateQuestionMode([FromBody] QuestionMode questionMode)
        {
            try
            {
                await _QuestionModeService.CreateAsync(questionMode);
                return Ok(new { });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpGet]
        [Route("cms/seeddb")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> SeedDatabase()
        {
            try
            {
                Dictionary<string, string> modes = new Dictionary<string, string>
                {
                    ["Gamification"] = "Gamification",
                    ["Selector"] = "Selector",
                    ["Buckets"] = "Drag n Drop Bucket",
                    ["Doppler"] = "Drag n Drop Plain",
                    ["Rhymification"] = "Rhymification"
                };

                foreach (KeyValuePair<string, string> entry in modes)
                {
                    QuestionMode questionMode = new QuestionMode { name = entry.Key, tag = entry.Value };
                    await _QuestionModeService.CreateAsync(questionMode);
                }
                
                return Ok(new { });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

    }
}
