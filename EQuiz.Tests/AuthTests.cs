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
using System.Collections.Generic;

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

        private Mock<IRepositoryUser<User>> _mockUserRepository;

        private JWTValidator _JWTValidator;

        private AuthController _authController = null;

        public void InitializeController()
        {
            var inMemorySettings = new Dictionary<string, string> {
                                            {"JWT:Secret", "JWTRefreshTokenHIGHsecuredPasswordVVVp1OH7Xzyr"},
                                            {"JWT:TokenValidityInMinutes", "60"},
                                            {"JWT:RefreshTokenValidityInDays", "7"},
                                            {"JWT:ValidIssuer", "JWTTestIssuer" },
                                            {"JWT:ValidAudience", "JWTTestAudience" }
                                        };

            IConfiguration _configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(inMemorySettings)
                .Build();


            _mockUserRepository = new Mock<IRepositoryUser<User>>();

            var mockLogger = new Mock<ILogger<AuthController>>();
            var mockParticipanRepository = new Mock<IRepositoryParticipant<Participant>>();
            var mockRefreshTokenRepository = new Mock<IRepositoryRefreshToken<RefreshToken>>();
            var mockUserService = new Mock<UserService>(_mockUserRepository.Object);
            var mockParticipantService = new Mock<ParticipantService>(mockParticipanRepository.Object);
            var mockRefreshTokenService = new Mock<RefreshTokenService>(mockRefreshTokenRepository.Object);
            var mockIHttpContextAccessor = new Mock<IHttpContextAccessor>();
            var mockJWTValidator = new Mock<JWTValidator>(_configuration);
            _userService = mockUserService.Object;
            _participantService = mockParticipantService.Object;
            _refreshTokenService = mockRefreshTokenService.Object;
            _httpContextAccessor = mockIHttpContextAccessor.Object;
            _logger = mockLogger.Object;
            _JWTValidator = mockJWTValidator.Object;
            _authController = new AuthController(_userService, _refreshTokenService, _configuration, _httpContextAccessor, _logger, _JWTValidator, _participantService);
            _authController.ControllerContext.HttpContext = new DefaultHttpContext();
        }
        [Fact]
        public async Task PostCMSAuthLoginSuccess()
        {
            if (_authController == null)
            {
                InitializeController();
            }
            string id = "123456";
            string email = "test@example.com";
            string password = "A@123456";
            string fullName = "Test User";

            _mockUserRepository.Setup(x => x.GetAsyncByEmail(It.IsAny<string>())).ReturnsAsync(new User { Email = email, FullName = fullName, Identifier = id, Id = id});
            _mockUserRepository.Setup(x => x.GetAsyncByEmailPassword(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(new User { Email = email });

            var result = await _authController?.Login(email, password) as Microsoft.AspNetCore.Mvc.ObjectResult;
            Assert.NotNull(result);
            var value = result?.Value as AuthDto;

            Assert.NotNull(value);
            Assert.NotNull(value?.accessToken);
            Assert.NotNull(value?.refreshToken);
            Assert.Equal(Resources.Resources.CMSAuthSuccessStatusCode, value?.status_code);
        }
        [Fact]
        public async Task PostCMSAuthLoginFailed()
        {
            if (_authController == null)
            {
                InitializeController();
            }
            string email = "test@example.com";
            string password = "A@123456";

            var result = await _authController?.Login(email, password) as Microsoft.AspNetCore.Mvc.UnauthorizedObjectResult;
            var value = result?.Value as AuthDto;

            Assert.NotNull(value);
            Assert.Equal(Resources.Resources.CMSAuthFailureMessage, value?.message);
            Assert.Equal(Resources.Resources.CMSAuthFailureStatusCode, value?.status_code);
            Assert.Equal(401, result?.StatusCode);
        }
    }
}