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
    public class QuestionModeControllerTests
    {
        private Mock<IRepositoryQuestionMode<QuestionMode>> _mockQuestionModeRepository;
        private Mock<IRepositoryUserTest<UserTest>> _mockUserTestRepository;
        private Mock<IRepositoryTest<Test>> _mockTestRepository;
        private Mock<IRepositoryParticipantTest<ParticipantTestViewModal>> _mockParticipantTestRepository;

        private QuestionModesService _questionModeService; 
        private AudioFilesService _audioFilesService;
        private TestsService _testsService;
        private Mock<ILogger<QuestionModeController>> _loggerMock;
        private Mock<Microsoft.AspNetCore.Hosting.IHostingEnvironment> _mockHostingEnvironment;
        private AudioFilesProcessor _audioFileProcessor;

        private QuestionModeController _questionModeController;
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

            _mockQuestionModeRepository = new Mock<IRepositoryQuestionMode<QuestionMode>>();
            _mockUserTestRepository = new Mock<IRepositoryUserTest<UserTest>>();
            _mockTestRepository = new Mock<IRepositoryTest<Test>>();
            _mockParticipantTestRepository = new Mock<IRepositoryParticipantTest<ParticipantTestViewModal>>();

            _questionModeService = new QuestionModesService(_mockQuestionModeRepository.Object);
            _testsService = new TestsService(_mockTestRepository.Object, _mockUserTestRepository.Object, _mockParticipantTestRepository.Object);
            _loggerMock = new Mock<ILogger<QuestionModeController>>();
            _mockHostingEnvironment = new Mock<Microsoft.AspNetCore.Hosting.IHostingEnvironment>();
            _audioFileProcessor = new AudioFilesProcessor(_mockHostingEnvironment.Object, mockAudioLogger.Object, _audioFilesService);

            _httpContextAccessor = new HttpContextAccessor();
            _questionModeController = new QuestionModeController(
                _questionModeService,
                _testsService,
                _loggerMock.Object,
                _mockHostingEnvironment.Object,
                _audioFileProcessor);
            _questionModeController.ControllerContext.HttpContext = new DefaultHttpContext() { User = principal };
            _httpContextAccessor.HttpContext = new DefaultHttpContext() { User = principal };
        }

        [Fact]
        public async Task GetAllQuestionModes_ValidRequest_ReturnsOkResult()
        {
            if (_questionModeController == null)
            {
                InitializeController();
            }
            // Arrange
            var questionModes = new List<QuestionMode> { new QuestionMode { Id = "1", name = "Mode 1" }, new QuestionMode { Id = "2", name = "Mode 2" } };
            _mockQuestionModeRepository.Setup(x => x.GetAsync()).ReturnsAsync(questionModes);

            // Act
            var result = await _questionModeController.GetAllQuestionModes();

            // Assert
            Assert.IsType<OkObjectResult>(result);
            var okResult = result as OkObjectResult;
            Assert.Equal(questionModes, okResult.Value.GetType().GetProperty("QuestionModes").GetValue(okResult.Value, null));
        }

        [Fact]
        public async Task GetAllQuestionModes_ExceptionThrown_ReturnsInternalServerErrorResult()
        {
            if (_questionModeController == null)
            {
                InitializeController();
            }
            // Arrange
            _mockQuestionModeRepository.Setup(x => x.GetAsync()).ThrowsAsync(new Exception());

            // Act
            var result = await _questionModeController.GetAllQuestionModes();

            // Assert
            Assert.IsType<ObjectResult>(result);
            var statusCodeResult = result as ObjectResult;
            Assert.Equal(StatusCodes.Status500InternalServerError, statusCodeResult.StatusCode);
        }

        [Fact]
        public async Task GetAllQuestionModes_NoQuestionModesFound_ReturnsNotFoundResult()
        {
            if (_questionModeController == null)
            {
                InitializeController();
            }
            // Arrange
            _mockQuestionModeRepository.Setup(x => x.GetAsync()).ReturnsAsync(null as List<QuestionMode>);

            // Act
            var result = await _questionModeController.GetAllQuestionModes();

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            var value = Assert.IsType<StatusMessageDto>(notFoundResult.Value);
            Assert.Equal("NOT_FOUND", value?.status_code);
        }
    }

}