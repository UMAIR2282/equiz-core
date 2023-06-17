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
    public class ResultsEndpointsTests
    {
        private Mock<IRepositoryUserTest<UserTest>> _mockUserTestRepository;
        private Mock<IRepositoryTest<Test>> _mockTestRepository;
        private Mock<IRepositoryParticipantTest<ParticipantTestViewModal>> _mockParticipantTestRepository;

        private QuestionModesService _questionModeService;
        private TestsService _testsService;
        private Mock<ILogger<ParticipantController>> _loggerMock;
        private Mock<Microsoft.AspNetCore.Hosting.IHostingEnvironment> _mockHostingEnvironment;
        private AudioFilesProcessor _audioFileProcessor;
        private AudioFilesService _audioFilesService;

        private ResultsController _controller;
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

            _testsService = new TestsService(_mockTestRepository.Object, _mockUserTestRepository.Object, _mockParticipantTestRepository.Object, _audioFilesService);
            _loggerMock = new Mock<ILogger<ParticipantController>>();
            _mockHostingEnvironment = new Mock<Microsoft.AspNetCore.Hosting.IHostingEnvironment>();
            _mockHostingEnvironment.Setup(x => x.ContentRootPath).Returns("testpath");
            _audioFileProcessor = new AudioFilesProcessor(_mockHostingEnvironment.Object, mockAudioLogger.Object, _audioFilesService);

            _httpContextAccessor = new HttpContextAccessor();
            _controller = new ResultsController(
                _testsService,
                _loggerMock.Object,
                _mockHostingEnvironment.Object,
                _audioFileProcessor);
            _controller.ControllerContext.HttpContext = new DefaultHttpContext() { User = principal };
            _httpContextAccessor.HttpContext = new DefaultHttpContext() { User = principal };
        }

        [Fact]
        public async Task CMSVisualization_ValidInput_ShouldReturnOkWithResponse()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            var token = "someToken";
            var tests = new List<UserTest>();
            tests.Add(new UserTest() { isFinished = false, questions = new List<UserTestQuestion>() });
            tests.Add(new UserTest() { isFinished = true, questions = new List<UserTestQuestion>() });
            _mockUserTestRepository.Setup(s => s.GetAsyncAllByToken(It.IsAny<string>()))
                            .ReturnsAsync(tests);
            _mockUserTestRepository.Setup(s => s.GetCompSubmissionsCount(It.IsAny<string>()))
                            .ReturnsAsync(1);
            _mockUserTestRepository.Setup(s => s.GetInprogressSubmissionsCount(It.IsAny<string>()))
                            .ReturnsAsync(1);

            var questions = new List<Question> { new Question { sequenceId= 1,
                promptEn="English Prompt - Selector",
                promptJa="English Prompt - Selector",
                isRequired= true,
                score= 20,
                interfaceTag=InterfaceTags.Selector,
                wordItems=new WordItems{ sequenceId=1, name="calary", fileName="Salary.mp4"}
            } };
            var additionalDetails = new AdditionalDetails { isRandomizeQuestions = true };

            var test = new Test
            {
                name = "Test 1",
                token = token,
                lastModifiedDate = DateTime.Now,
                additionalDetails = additionalDetails,
                questions = questions
            };

            _mockTestRepository.Setup(x => x.GetAsyncByToken(token))
                .ReturnsAsync(test);

            // Act
            var result = await _controller.CMSVisualization(token);

            // Assert
            Assert.NotNull(result);
            var okObjectResult = Assert.IsType<OkObjectResult>(result);
            var dto = Assert.IsType<UserTestDataResponseDto>(okObjectResult.Value);
            Assert.NotNull(dto?.data);
            Assert.NotNull(dto?.data?.submission);
            Assert.NotNull(dto?.data?.token);
            Assert.Equal(Resources.Resources.CMSVisualizationGetSuccessCode, dto?.status_code);
            _mockUserTestRepository.Verify(s => s.GetAsyncAllByToken(It.IsAny<string>()), Times.Once);
        }

        [Fact]
        public async Task CMSVisualization_NullResults_ShouldNotReturnSubmission()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            var token = "someToken";
            var tests = new List<UserTest>();
            //tests.Add(new UserTest() {  questions = new List<UserTestQuestion>() });

            _mockUserTestRepository.Setup(s => s.GetAsyncAllByToken(It.IsAny<string>()))
                            .ReturnsAsync(tests);
            _mockUserTestRepository.Setup(s => s.GetCompSubmissionsCount(It.IsAny<string>()))
                            .ReturnsAsync(0);
            _mockUserTestRepository.Setup(s => s.GetInprogressSubmissionsCount(It.IsAny<string>()))
                            .ReturnsAsync(0);
            var questions = new List<Question> { new Question { sequenceId= 1,
                promptEn="English Prompt - Selector",
                promptJa="English Prompt - Selector",
                isRequired= true,
                score= 20,
                interfaceTag=InterfaceTags.Selector,
                wordItems=new WordItems{ sequenceId=1, name="calary", fileName="Salary.mp4"}
            } };
            var additionalDetails = new AdditionalDetails { isRandomizeQuestions = true };

            var test = new Test
            {
                name = "Test 1",
                token = token,
                lastModifiedDate = DateTime.Now,
                additionalDetails = additionalDetails,
                questions = questions
            };

            _mockTestRepository.Setup(x => x.GetAsyncByToken(token))
                .ReturnsAsync(test);
            // Act
            var result = await _controller.CMSVisualization(token);

            // Assert
            Assert.NotNull(result);
            var okObjectResult = Assert.IsType<OkObjectResult>(result);
            var dto = Assert.IsType<UserTestDataResponseDto>(okObjectResult.Value);
            Assert.NotNull(dto?.data?.token);
            Assert.Null(dto?.data?.submission);
            Assert.Equal(Resources.Resources.CMSVisualizationGetNoResponseSuccessCode, dto?.status_code);
            _mockUserTestRepository.Verify(s => s.GetAsyncAllByToken(It.IsAny<string>()), Times.Once);
        }

        [Fact]
        public async Task GetTestResult_ValidInput_ShouldReturnOkWithResponse()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            var token = "someToken";
            ConfigFile.ResourcesRootFolder = "testResultsRootFolderPath";
            ConfigFile.TestResultsFolder = "testResultsFolderPath";
            ConfigFile.eQuizAPIBase = "eQuizAPIBasePath";

            //Path.Combine(ConfigFile.eQuizAPIBase, ConfigFile.ResourcesRootFolder, ConfigFile.AudioRootFolder);
            var tests = new List<ParticipantTestViewModal>();

            var additionalDetails = new AdditionalDetails
            {
                timer = new Objects.Timer
                {
                    isEnabled = true,
                    minutes = 0,
                    seconds = 0
                },
                deadline = new Deadline
                {
                    isEnabled = true,
                    dateTime = DateTime.UtcNow
                },
                isRandomizeQuestions = true,
                isRandomizeChoices = false,
                replaySoundLimit = 0,
                isUnlimitedReplay = true
            };
            tests.Add(new ParticipantTestViewModal()
            {
                isFinished = false,
                additionalDetails = additionalDetails,
                questions = new List<UserTestQuestion>()
            });
            tests.Add(new ParticipantTestViewModal()
            {
                isFinished = true,
                additionalDetails = additionalDetails,
                questions = new List<UserTestQuestion>()
            });

            var userTests = new List<UserTest>();
            userTests.Add(new UserTest() { isFinished = false, questions = new List<UserTestQuestion>() });
            userTests.Add(new UserTest() { isFinished = true, questions = new List<UserTestQuestion>() });

            _mockUserTestRepository.Setup(s => s.GetAsyncAllByToken(It.IsAny<string>()))
                            .ReturnsAsync(userTests);
            _mockParticipantTestRepository.Setup(s => s.GetAsyncTestResult(It.IsAny<string>()))
                            .ReturnsAsync(tests);

            // Act
            var result = await _controller.GetTestResult(token);

            // Assert
            Assert.NotNull(result);
            var okObjectResult = Assert.IsType<OkObjectResult>(result);
            var dto = Assert.IsType<UserTestDetailDto>(okObjectResult.Value);
            Assert.NotNull(dto.resultFile);
            Assert.Equal(Resources.Resources.CMSTestResultGetSuccessCode, dto.status_code);
            _mockParticipantTestRepository.Verify(s => s.GetAsyncTestResult(It.IsAny<string>()), Times.Once);
        }

        [Fact]
        public async Task GetTestResult_ReturnsInternalServerError_WhenExceptionOccurs()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            var token = "someToken";
            var tests = new List<ParticipantTestViewModal>();
            _mockParticipantTestRepository.Setup(s => s.GetAsyncTestResult(It.IsAny<string>()))
                            .ThrowsAsync(new Exception());

            // Act
            var result = await _controller.GetTestResult(token);

            // Assert
            var statusCodeResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, statusCodeResult.StatusCode);
        }
    }
}