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
using System.Security.Claims;
using System.Collections.Generic;
using System;
using Microsoft.AspNetCore.Mvc;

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
        private Mock<IRepositoryRefreshToken<RefreshToken>> _mockRefreshTokenRepository;
        private Mock<IRepositoryParticipant<Participant>> _mockParticipanRepository;

        private JWTValidator _JWTValidator;

        private AuthController _authController = null;
        private string _password;

        private User _user;

        public void InitializeController()
        {
            _password = "A@123456";
            string id = "123456";
            string email = "test@example.com";
            string fullName = "Test User";

            Dictionary<string, string> inMemorySettings = new Dictionary<string, string> {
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
            _mockRefreshTokenRepository = new Mock<IRepositoryRefreshToken<RefreshToken>>();
            _mockParticipanRepository = new Mock<IRepositoryParticipant<Participant>>();

            var mockLogger = new Mock<ILogger<AuthController>>();
            var mockUserService = new Mock<UserService>(_mockUserRepository.Object);
            var mockParticipantService = new Mock<ParticipantService>(_mockParticipanRepository.Object);

            var ipAddress = new byte[] { 192, 168, 0, 1 };

            _userService = mockUserService.Object;
            _participantService = mockParticipantService.Object;
            _refreshTokenService = new RefreshTokenService(_mockRefreshTokenRepository.Object);
            _httpContextAccessor = new HttpContextAccessor();
            _logger = mockLogger.Object;
            _JWTValidator = new JWTValidator(_configuration);
            _authController = new AuthController(_userService, _refreshTokenService, _configuration, _httpContextAccessor, _logger, _JWTValidator, _participantService);
            _authController.ControllerContext.HttpContext = new DefaultHttpContext();
            _httpContextAccessor.HttpContext = new DefaultHttpContext();
            _user = new User { Email = email, FullName = fullName, Identifier = id, Id = id, RoleId = 2 };

            _authController.ControllerContext.HttpContext.Connection.RemoteIpAddress = new System.Net.IPAddress(ipAddress);
            _httpContextAccessor.HttpContext.Connection.RemoteIpAddress = new System.Net.IPAddress(ipAddress);
        }
        [Fact]
        public async Task PostCMSAuthLoginSuccess()
        {
            if (_authController == null)
            {
                InitializeController();
            }

            _mockUserRepository.Setup(x => x.GetAsyncByEmail(It.IsAny<string>())).ReturnsAsync(_user);
            _mockUserRepository.Setup(x => x.GetAsyncByEmailPassword(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(new User { Email = _user.Email });

            var result = await _authController?.Login(new LoginDto { email = _user.Email, password = _password }) as Microsoft.AspNetCore.Mvc.ObjectResult;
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

            var result = await _authController?.Login(new LoginDto { email = email, password = _password }) as Microsoft.AspNetCore.Mvc.UnauthorizedObjectResult;
            var value = result?.Value as AuthDto;

            Assert.NotNull(value);
            Assert.Equal(Resources.Resources.CMSAuthFailureMessage, value?.message);
            Assert.Equal(Resources.Resources.CMSAuthFailureStatusCode, value?.status_code);
            Assert.Equal(401, result?.StatusCode);
        }
        [Fact]
        public async Task PatchCMSAuthMakeRefreshTokenVoid()
        {
            if (_authController == null)
            {
                InitializeController();
            }
            string refreshToken = "DkSb1pn5LRh/md9jJOE2awmOZKCt/LRziaAft4DW0YImOkSl+1HlueG98P9ZNZZwC8ZW6GhEmJ5JXfK4O6VRGA==";
            string accessToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJFbWFpbCI6InRlc3RAZXhhbXBsZS5jb20iLCJGdWxsTmFtZSI6IlRlc3QgVXNlciIsIklkZW50aWZpZXIiOiIxMjM0NTYiLCJJZCI6IjEyMzQ1NiIsImh0dHA6Ly9zY2hlbWFzLnhtbHNvYXAub3JnL3dzLzIwMDUvMDUvaWRlbnRpdHkvY2xhaW1zL25hbWVpZGVudGlmaWVyIjoiMTIzNDU2IiwiaHR0cDovL3NjaGVtYXMueG1sc29hcC5vcmcvd3MvMjAwNS8wNS9pZGVudGl0eS9jbGFpbXMvbmFtZSI6InRlc3RAZXhhbXBsZS5jb20iLCJodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dzLzIwMDgvMDYvaWRlbnRpdHkvY2xhaW1zL3JvbGUiOiJBZG1pbmlzdHJhdG9yIiwiZXhwIjoxNjc3Njc4NzM2LCJpc3MiOiJKV1RUZXN0SXNzdWVyIiwiYXVkIjoiSldUVGVzdEF1ZGllbmNlIn0.TAn-NmBq-YGPChWVBOWlgjradzT4NPGRMhgT7xwU90k";
            string ip = "192.168.0.1";

            _httpContextAccessor.HttpContext.Request.Headers.Add("Authorization", "Bearer " + accessToken);

            var result = await _authController?.MakeRefreshTokenVoid(new AuthDto { refreshToken = refreshToken }) as ObjectResult;
            Assert.NotNull(result);
            var value = result?.Value as AuthDto;

            Assert.NotNull(value);
            Assert.Equal(Resources.Resources.CMSAuthRefreshTokenPatchFailureStatusCode, value?.status_code);
        }


        [Fact]
        public async Task RegenrateTokenUsingRefreshToken_WithValidRefreshToken_ReturnsOk()
        {
            if (_authController == null)
            {
                InitializeController();
            }
            // Arrange
            string refreshToken = "DkSb1pn5LRh/md9jJOE2awmOZKCt/LRziaAft4DW0YImOkSl+1HlueG98P9ZNZZwC8ZW6GhEmJ5JXfK4O6VRGA==";
            string accessToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJFbWFpbCI6InRlc3RAZXhhbXBsZS5jb20iLCJGdWxsTmFtZSI6IlRlc3QgVXNlciIsIklkZW50aWZpZXIiOiIxMjM0NTYiLCJJZCI6IjEyMzQ1NiIsImh0dHA6Ly9zY2hlbWFzLnhtbHNvYXAub3JnL3dzLzIwMDUvMDUvaWRlbnRpdHkvY2xhaW1zL25hbWVpZGVudGlmaWVyIjoiMTIzNDU2IiwiaHR0cDovL3NjaGVtYXMueG1sc29hcC5vcmcvd3MvMjAwNS8wNS9pZGVudGl0eS9jbGFpbXMvbmFtZSI6InRlc3RAZXhhbXBsZS5jb20iLCJodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dzLzIwMDgvMDYvaWRlbnRpdHkvY2xhaW1zL3JvbGUiOiJBZG1pbmlzdHJhdG9yIiwiZXhwIjoxNjc3Njc4NzM2LCJpc3MiOiJKV1RUZXN0SXNzdWVyIiwiYXVkIjoiSldUVGVzdEF1ZGllbmNlIn0.TAn-NmBq-YGPChWVBOWlgjradzT4NPGRMhgT7xwU90k";
            var roleName = "UserRole";
            var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, _user.Id.ToString()),
                    new Claim(ClaimTypes.Role, roleName)
                };
            var newRefreshToken = "new_refresh_token";
            var refreshTokenValidityInDays = 7;
            var expires = DateTime.UtcNow.AddDays(refreshTokenValidityInDays);
            var refreshTokenModel = new RefreshToken
            {
                Token = refreshToken,
                Expires = expires,
                IsExpired = false,
                UserId = _user.Id,
            };

            _mockRefreshTokenRepository.Setup(x => x.GetAsyncByToken(It.IsAny<string>())).ReturnsAsync(refreshTokenModel);
            _mockUserRepository.Setup(x => x.GetAsync(It.IsAny<string>())).ReturnsAsync(_user);

            // Act
            var result = await _authController?.RegenrateTokenUsingRefreshToken(new AuthDto { refreshToken = refreshToken });

            // Assert
            var okResult = Assert.IsType<ObjectResult>(result);
            var resultValue = (okResult?.Value as AuthDto);
            Assert.NotNull(resultValue?.accessToken);
            Assert.NotNull(resultValue?.refreshToken);
            Assert.Equal(Resources.Resources.CMSAuthRefreshTokenPostSuccessStatusCode, resultValue?.status_code);
        }

        [Fact]
        public async Task RegisterUser_ReturnsOk()
        {
            if (_authController == null)
            {
                InitializeController();
            }
            // Arrange
            string refreshToken = "DkSb1pn5LRh/md9jJOE2awmOZKCt/LRziaAft4DW0YImOkSl+1HlueG98P9ZNZZwC8ZW6GhEmJ5JXfK4O6VRGA==";
            string accessToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJFbWFpbCI6InRlc3RAZXhhbXBsZS5jb20iLCJGdWxsTmFtZSI6IlRlc3QgVXNlciIsIklkZW50aWZpZXIiOiIxMjM0NTYiLCJJZCI6IjEyMzQ1NiIsImh0dHA6Ly9zY2hlbWFzLnhtbHNvYXAub3JnL3dzLzIwMDUvMDUvaWRlbnRpdHkvY2xhaW1zL25hbWVpZGVudGlmaWVyIjoiMTIzNDU2IiwiaHR0cDovL3NjaGVtYXMueG1sc29hcC5vcmcvd3MvMjAwNS8wNS9pZGVudGl0eS9jbGFpbXMvbmFtZSI6InRlc3RAZXhhbXBsZS5jb20iLCJodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dzLzIwMDgvMDYvaWRlbnRpdHkvY2xhaW1zL3JvbGUiOiJBZG1pbmlzdHJhdG9yIiwiZXhwIjoxNjc3Njc4NzM2LCJpc3MiOiJKV1RUZXN0SXNzdWVyIiwiYXVkIjoiSldUVGVzdEF1ZGllbmNlIn0.TAn-NmBq-YGPChWVBOWlgjradzT4NPGRMhgT7xwU90k";

            var roleName = "UserRole";
            var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, _user.Id.ToString()),
                    new Claim(ClaimTypes.Role, roleName)
                };
            var newRefreshToken = "new_refresh_token";
            var refreshTokenValidityInDays = 7;
            var expires = DateTime.UtcNow.AddDays(refreshTokenValidityInDays);
            var refreshTokenModel = new RefreshToken
            {
                Token = refreshToken,
                Expires = expires,
                IsExpired = false,
                UserId = _user.Id,
            };

            _mockUserRepository.Setup(x => x.GetAsyncByEmail(It.IsAny<string>())).ReturnsAsync(null as User);
            _mockRefreshTokenRepository.Setup(x => x.GetAsyncByToken(It.IsAny<string>())).ReturnsAsync(refreshTokenModel);
            _mockUserRepository.Setup(x => x.CreateAsync(It.IsAny<User>()));

            // Act
            var result = await _authController?.Register(new RegisterDto { email = _user.Email, fullName = _user.FullName, identifier = _user.Id, roleId = 2, password = _password }); ;

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var resultValue = (okResult?.Value as RegisterDto);
            Assert.NotNull(resultValue?.status_code);
            Assert.NotNull(resultValue?.identifier);
            Assert.NotNull(resultValue?.email);
        }

        [Fact]
        public async Task Identifier_Exists_NotExists()
        {
            if (_authController == null)
            {
                InitializeController();
            }

            string existingIdentifier = "test@example.com";
            string nonExistingIdentifier = "newuser@example.com";

            _mockUserRepository.Setup(m => m.GetAsyncByEmail(existingIdentifier))
                .ReturnsAsync(new User { Id = _user.Id.ToString(), Email = existingIdentifier });
            _mockUserRepository.Setup(m => m.GetAsyncByEmail(nonExistingIdentifier))
                .ReturnsAsync((User)null);

            // Act
            var existingResult = await _authController?.IdentifierExists(existingIdentifier);
            var nonExistingResult = await _authController?.IdentifierExists(nonExistingIdentifier);

            // Assert
            Assert.NotEqual("test@example.com", existingResult);
            Assert.NotNull(existingResult);
            Assert.Equal("newuser@example.com", nonExistingResult);
        }

        [Fact]
        public async Task FrontendLogin_ReturnsOk_WhenUserExists()
        {
            if (_authController == null)
            {
                InitializeController();
            }

            string identifier = "user@example.com";

            var participant = new Participant()
            {
                Id = _user.Id.ToString(),
                Identifier = identifier
            };

            _mockParticipanRepository.Setup(x => x.GetAsyncByIdentifier(identifier))
                .ReturnsAsync(participant);


            RefreshToken refreshTokenInfo = null;
            _mockRefreshTokenRepository.Setup(x => x.GetAsyncByUser(participant.Id))
                .ReturnsAsync(refreshTokenInfo);
            _mockRefreshTokenRepository.Setup(x => x.CreateAsync(It.IsAny<RefreshToken>()))
                .Callback<RefreshToken>(x => refreshTokenInfo = x)
                .Returns(Task.CompletedTask);
            _mockRefreshTokenRepository.Setup(x => x.UpdateAsync(It.IsAny<string>(), It.IsAny<RefreshToken>()))
                .Callback<string, RefreshToken>((id, x) => refreshTokenInfo = x)
                .Returns(Task.CompletedTask);

            // Act
            var result = await _authController.FrontendLogin(new AuthDto { Identifier = identifier }) as ObjectResult;
            var response = result.Value as AuthDto;

            Assert.NotNull(response.accessToken);
            Assert.NotNull(response.refreshToken);
            Assert.Equal(Resources.Resources.FrontendAuthSuccessStatusCode, response.status_code);

            _mockParticipanRepository.Verify(x => x.GetAsyncByIdentifier(identifier), Times.Once);

            _mockRefreshTokenRepository.Verify(x => x.GetAsyncByUser(participant.Id), Times.Once);
            _mockRefreshTokenRepository.Verify(x => x.CreateAsync(It.IsAny<RefreshToken>()), Times.Once);
            _mockRefreshTokenRepository.Verify(x => x.UpdateAsync(It.IsAny<string>(), It.IsAny<RefreshToken>()), Times.Never);
        }

        [Fact]
        public async Task FrontendLogin_ReturnsUnauthorized_WhenUserDoesNotExist()
        {
            if (_authController == null)
            {
                InitializeController();
            }
            // Arrange
            var expectedMessage = Resources.Resources.FrontendAuthFailureMessage;
            var expectedStatusCode = Resources.Resources.FrontendAuthSuccessStatusCode;
            var expectedException = new Exception("Test exception");

            _mockParticipanRepository
                .Setup(x => x.GetAsyncByIdentifier(It.IsAny<string>()))
                .ReturnsAsync((Participant)null);


            // Act
            var result = await _authController.FrontendLogin(new AuthDto { Identifier = "invalidIdentifier" }) as ObjectResult;
            var value = result.Value as StatusMessageDto;

            Assert.Equal(401, result.StatusCode);
            Assert.Equal(Resources.Resources.FrontendAuthFailureMessage, value?.message);
            Assert.Equal(Resources.Resources.FrontendAuthFailureStatusCode, value?.status_code);
            

            _mockParticipanRepository.Verify(x => x.GetAsyncByIdentifier(It.IsAny<string>()), Times.Once);
        }

        [Fact]
        public async Task MakeFrontendRefreshTokenVoid_ReturnsOk_WhenTokenIsValidAndRefreshTokenIsProvided()
        {
            if (_authController == null)
            {
                InitializeController();
            }
            // Arrange
            string accessToken = "valid_access_token";
            string refreshToken = "valid_refresh_token";
            string ipAddress = "192.168.0.1";

            _httpContextAccessor.HttpContext.Request.Headers.Add("Authorization", "Bearer " + accessToken);
            _mockRefreshTokenRepository.Setup(x => x.GetAsyncByToken(refreshToken)).ReturnsAsync(new RefreshToken
            {
                Token = refreshToken,
                Expires = DateTime.Now.AddMinutes(5),
                IsExpired = false,
                IsActive = true
            });
            _mockRefreshTokenRepository.Setup(x => x.UpdateAsync(It.IsAny<string>(), It.IsAny<RefreshToken>())).Returns(Task.CompletedTask);

            // Act
            var result = await _authController.MakeFrontendRefreshTokenVoid(new AuthDto { refreshToken = refreshToken });

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var message = Assert.IsType<StatusMessageDto>(okResult.Value);
            Assert.Equal(Resources.Resources.FrontendAuthRefreshTokenPatchInvalidTokenValidRefreshTokenSuccessStatusCode, message.status_code);
        }

        [Fact]
        public async Task RegenrateFrontendTokenUsingRefreshToken_WithValidRefreshToken_ReturnsNewTokens()
        {
            if (_authController == null)
            {
                InitializeController();
            }
            // Arrange
            var refreshToken = "valid_refresh_token";

            var existingRefreshToken = new RefreshToken
            {
                Token = refreshToken,
                UserId = _user.Id.ToString(),
                Expires = DateTime.UtcNow.AddDays(7),
                IsExpired = false
            };
            _mockRefreshTokenRepository.Setup(x => x.GetAsyncByToken(refreshToken)).ReturnsAsync(existingRefreshToken);
            _mockUserRepository.Setup(x => x.GetAsync(existingRefreshToken.UserId)).ReturnsAsync(_user);


            // Act
            var result = await _authController.RegenrateFrontendTokenUsingRefreshToken(new AuthDto { refreshToken = refreshToken });

            // Assert
            var okResult = Assert.IsType<ObjectResult>(result);
            var authDto = Assert.IsType<AuthDto>(okResult.Value);
            Assert.NotNull(authDto.accessToken);
            Assert.NotNull(authDto.refreshToken);
            Assert.Equal(Resources.Resources.FrontendAuthRefreshTokenPostSuccessStatusCode, authDto.status_code);
        }
    }
}