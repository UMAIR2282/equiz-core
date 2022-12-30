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
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace EQuiz.Controllers
{
    [Route("api")]
    [ApiController]
    public class FrontendController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private IHttpContextAccessor _httpContextAccessor;

        private readonly UserService _userService;
        private readonly RefreshTokenService _refreshTokenService;
        private readonly ILogger<AdministratorController> _logger;

        private readonly JWTValidator _JWTValidator;

        public FrontendController(UserService userService, RefreshTokenService refreshTokenService, IConfiguration configuration, IHttpContextAccessor httpContextAccessor, ILogger<AdministratorController> logger, JWTValidator jWTValidator)
        {
            _userService = userService;
            _refreshTokenService = refreshTokenService;
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
            _JWTValidator = jWTValidator;
        }

        
    }
}
