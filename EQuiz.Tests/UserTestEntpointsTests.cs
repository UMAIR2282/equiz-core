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
using System.Text;
using System.IO;
using System.Threading;

namespace EQuiz.Tests
{
    public class UserTestEntpointsTests
    {
        private Mock<IRepositoryUserTest<UserTest>> _mockUserTestRepository;
        private Mock<IRepositoryTest<Test>> _mockTestRepository;
        private Mock<IRepositoryParticipantTest<ParticipantTestViewModal>> _mockParticipantTestRepository;

        private QuestionModesService _questionModeService;
        private TestsService _testsService;
        private Mock<ILogger<ParticipantController>> _loggerMock;
        private Mock<Microsoft.AspNetCore.Hosting.IHostingEnvironment> _mockHostingEnvironment;
        private AudioFilesProcessor _audioFileProcessor;

        private UserTestController _controller;
        private IHttpContextAccessor _httpContextAccessor;
        private readonly string _userId = "user123";

        public void InitializeController()
        {
            var claims = new List<Claim>()
            {
                new Claim(ClaimTypes.NameIdentifier, _userId)
            };
            var identity = new ClaimsIdentity(claims);
            var principal = new ClaimsPrincipal(identity);
            var mockAudioLogger = new Mock<ILogger<AudioFilesProcessor>>();

            _mockUserTestRepository = new Mock<IRepositoryUserTest<UserTest>>();
            _mockTestRepository = new Mock<IRepositoryTest<Test>>();
            _mockParticipantTestRepository = new Mock<IRepositoryParticipantTest<ParticipantTestViewModal>>();

            _testsService = new TestsService(_mockTestRepository.Object, _mockUserTestRepository.Object, _mockParticipantTestRepository.Object);
            _loggerMock = new Mock<ILogger<ParticipantController>>();
            _mockHostingEnvironment = new Mock<Microsoft.AspNetCore.Hosting.IHostingEnvironment>();
            _audioFileProcessor = new AudioFilesProcessor(_mockHostingEnvironment.Object, mockAudioLogger.Object);

            _httpContextAccessor = new HttpContextAccessor();
            _controller = new UserTestController(
                _testsService,
                _loggerMock.Object,
                _mockHostingEnvironment.Object,
                _audioFileProcessor);
            _controller.ControllerContext.HttpContext = new DefaultHttpContext() { User = principal };
            _httpContextAccessor.HttpContext = new DefaultHttpContext() { User = principal };
        }


        [Fact]
        public async Task GetTest_ValidInput_ReturnsOkResult()
        {
            if(_controller == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "testToken";
            UserTest userTest = new UserTest();

            _mockUserTestRepository.Setup(s => s.GetAsyncByToken(token, _userId)).ReturnsAsync(userTest);

            // Act
            var result = await _controller.GetTest(token);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var model = Assert.IsAssignableFrom<UserTestDetailDto>(okResult.Value);
            Assert.Equal(userTest, model.test);
            Assert.Equal(Resources.Resources.FrontendTestGetSuccessCode, model.status_code);
        }

        [Fact]
        public async Task GetTest_TestNotFound_ReturnsNotFoundResult()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "testToken";

            _mockUserTestRepository.Setup(s => s.GetAsyncByToken(token, _userId)).ReturnsAsync((UserTest)null);

            // Act
            var result = await _controller.GetTest(token);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            var model = Assert.IsAssignableFrom<UserTestDetailDto>(notFoundResult.Value);
            Assert.Equal(Resources.Resources.FrontendTestGetFailureCode, model.status_code);
        }

        [Fact]
        public async Task GetTest_ExceptionThrown_ReturnsInternalServerError()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "testToken";
            _mockUserTestRepository.Setup(s => s.GetAsyncByToken(token, _userId)).ThrowsAsync(new Exception());

            // Act
            var result = await _controller.GetTest(token);

            // Assert
            var statusCodeResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, statusCodeResult.StatusCode);
        }
    }

}