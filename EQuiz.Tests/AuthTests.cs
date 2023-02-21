using Xunit;
using EQuiz.Controllers;
using Microsoft.Extensions.Logging;
using Moq;
using EQuiz.BAL.Services;
using EQuiz.DAL.Contracts;
using EQuiz.Objects;
using EQuiz.Utility;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System.Threading.Tasks;
using System.Net.Http;
using System.Web.Http;

namespace EQuiz.Tests
{
    public class AuthTests
    {
        private IConfiguration _configuration;
        private IHttpContextAccessor _httpContextAccessor;

        private UserService _userService;
        private ParticipantService _participantService;
        private RefreshTokenService _refreshTokenService;
        private ILogger<AuthController> _logger;

        private JWTValidator _JWTValidator;

        private AuthController _authController = null;

        public void InitializeController()
        {
            var mockLogger = new Mock<ILogger<AuthController>>();
            var mockUserRepository = new Mock<IRepositoryUser<User>>();
            var mockParticipanRepository = new Mock<IRepositoryParticipant<Participant>>();
            var mockRefreshTokenRepository = new Mock<IRepositoryRefreshToken<RefreshToken>>();
            var mockUserService = new Mock<UserService>(mockUserRepository.Object);
            var mockParticipantService = new Mock<ParticipantService>(mockUserRepository.Object);
            var mockRefreshTokenService = new Mock<RefreshTokenService>(mockRefreshTokenRepository.Object);
            var mockIConfiguration = new Mock<IConfiguration>();
            var mockIHttpContextAccessor = new Mock<IHttpContextAccessor>();
            var mockJWTValidator = new Mock<JWTValidator>(mockIConfiguration.Object);
            _userService = mockUserService.Object;
            _participantService = mockParticipantService.Object;
            _refreshTokenService = mockRefreshTokenService.Object;
            _configuration = mockIConfiguration.Object;
            _httpContextAccessor = mockIHttpContextAccessor.Object;
            _logger = mockLogger.Object;
            _JWTValidator = mockJWTValidator.Object;
            _authController = new AuthController(_userService, _refreshTokenService, _configuration, _httpContextAccessor, _logger, _JWTValidator, _participantService);
            _authController.ControllerContext.HttpContext = new DefaultHttpContext();
        }
        [Fact]
        public async Task PostCMSAuth()
        {
            if(_authController == null)
            {
                InitializeController();
            }
            string email = "test@example.com";
            string password = "A@123456";
            var result = await _authController?.Login(email, password) as Microsoft.AspNetCore.Mvc.UnauthorizedObjectResult;
            var value = result?.Value as AuthDto;

            Assert.NotNull(value);
            Assert.Equal("Incorrect Login credentials. Please try again!", value?.message);
            Assert.Equal("LOGIN_FAILURE", value?.status_code);
            Assert.Equal(401, result?.StatusCode);
        }
    }
}