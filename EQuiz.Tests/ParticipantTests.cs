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
    public class ParticipantTests
    {
        private IConfiguration _configuration;
        private IHttpContextAccessor _httpContextAccessor;

        private TestsService _testsService;
        private ParticipantService _participantService;
        private RefreshTokenService _refreshTokenService;
        private AudioFilesProcessor _audioFilesProcessor;
        private AudioFilesService _audioFilesService;
        private ILogger<ParticipantController> _logger;

        private Mock<IRepositoryUserTest<UserTest>> _mockUserTestRepository;
        private Mock<IRepositoryTest<Test>> _mockTestRepository;
        private Mock<IRepositoryParticipant<Participant>> _mockParticipantRepository;
        private Mock<IRepositoryParticipantTest<ParticipantTestViewModal>> _mockParticipantTestRepository;

        private ParticipantController _controller = null;
        private Mock<IFormFile> _formFileMock;

        public void InitializeController()
        {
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

            _mockUserTestRepository = new Mock<IRepositoryUserTest<UserTest>>();
            _mockTestRepository = new Mock<IRepositoryTest<Test>>();
            _mockParticipantRepository = new Mock<IRepositoryParticipant<Participant>>();
            _mockParticipantTestRepository = new Mock<IRepositoryParticipantTest<ParticipantTestViewModal>>();

            var mockHostingEnvironment = new Mock<Microsoft.AspNetCore.Hosting.IHostingEnvironment>();
            var mockLogger = new Mock<ILogger<ParticipantController>>();
            var mockAudioFilesLogger = new Mock<ILogger<AudioFilesProcessor>>();
            var mockParticipantService = new Mock<ParticipantService>(_mockParticipantRepository.Object);

            _participantService = mockParticipantService.Object;
            _testsService = new TestsService(_mockTestRepository.Object, _mockUserTestRepository.Object, _mockParticipantTestRepository.Object, _audioFilesService);
            _httpContextAccessor = new HttpContextAccessor();
            _logger = mockLogger.Object;
            _audioFilesProcessor = new AudioFilesProcessor(mockHostingEnvironment.Object, mockAudioFilesLogger.Object, _audioFilesService);
            _formFileMock = new Mock<IFormFile>();

            _controller = new ParticipantController(_participantService, _testsService, _logger, mockHostingEnvironment.Object, _audioFilesProcessor);
            _controller.ControllerContext.HttpContext = new DefaultHttpContext();
            _httpContextAccessor.HttpContext = new DefaultHttpContext();
        }

        [Fact]
        public async Task GetAllParticipants_ReturnsOkResult_WhenParticipantsExist()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            var participants = new List<Participant> { new Participant { Id = "1", Identifier = "1234567890" }, new Participant { Id = "2", Identifier = "2345678901" } };
            _mockParticipantRepository.Setup(service => service.GetAsync()).ReturnsAsync(participants);

            // Act
            var result = await _controller.GetAllParticipants();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var response = Assert.IsType<ParticipantsDto>(okResult.Value);
            Assert.Equal(Resources.Resources.CMSParticipantGetSuccessStatusCode, response?.status_code);
            Assert.Equal("1234567890,2345678901", response?.users);
            Assert.Equal(2, response?.total);
        }

        [Fact]
        public async Task GetAllParticipants_ReturnsNotFoundResult_WhenParticipantsDoNotExist()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            _mockParticipantRepository.Setup(service => service.GetAsync()).ReturnsAsync((List<Participant>)null);

            // Act
            var result = await _controller.GetAllParticipants();

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            var response = Assert.IsType<StatusMessageDto>(notFoundResult.Value);
            Assert.Equal(Resources.Resources.CMSParticipantGetFailureMessage, response?.message);
            Assert.Equal(Resources.Resources.CMSParticipantGetFailureStatusCode, response?.status_code);
        }

        [Fact]
        public async Task GetAllParticipants_ReturnsInternalServerError_WhenServiceThrowsException()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            _mockParticipantRepository.Setup(service => service.GetAsync()).ThrowsAsync(new Exception("Internal server error"));

            // Act
            var result = await _controller.GetAllParticipants();

            // Assert
            var statusCodeResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, statusCodeResult.StatusCode);
        }

        [Fact]
        public async Task GetParticipantByIdentifier_ExistingParticipant_ReturnsNoContent()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            string identifier = "123456789";
            Participant participant = new Participant { Identifier = identifier };
            _mockParticipantRepository.Setup(s => s.GetAsyncByIdentifier(identifier)).ReturnsAsync(participant);

            // Act
            var result = await _controller.GetParticipantByIdentifier(identifier);

            // Assert
            Assert.IsType<NoContentResult>(result);
        }

        [Fact]
        public async Task GetParticipantByIdentifier_NonExistingParticipant_ReturnsNotFound()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            string identifier = "123456789";
            _mockParticipantRepository.Setup(s => s.GetAsyncByIdentifier(identifier)).ReturnsAsync(null as Participant);

            // Act
            var result = await _controller.GetParticipantByIdentifier(identifier);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task GetParticipantByIdentifier_ServiceThrowsException_ReturnsInternalServerError()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            string identifier = "123456789";
            _mockParticipantRepository.Setup(s => s.GetAsyncByIdentifier(identifier)).ThrowsAsync(new Exception());

            // Act
            var result = await _controller.GetParticipantByIdentifier(identifier);

            // Assert
            var statusCodeResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, statusCodeResult.StatusCode);
        }

        [Fact]
        public async Task CreateParticipant_ReturnsOkResult_WhenParticipantIsCreated()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            CreateParticipantDto model = new CreateParticipantDto { identifier = "1234567890"};
            _mockParticipantRepository.Setup(x => x.GetAsyncByIdentifier(model.identifier)).ReturnsAsync(null as Participant);
            _mockParticipantRepository.Setup(x => x.CreateAsync(It.IsAny<Participant>())).Returns(Task.CompletedTask);

            // Act
            var result = await _controller.CreateParticipant(model);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var response = Assert.IsType<StatusMessageDto>(okResult.Value);
            Assert.Equal(Resources.Resources.CMSParticipantPostSuccessStatusCode, response.status_code);
        }

        [Fact]
        public async Task CreateParticipant_ReturnsConflictResult_WhenParticipantAlreadyExists()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            CreateParticipantDto model = new CreateParticipantDto { identifier = "1234567890" };
            var participant = new Participant { Identifier = model.identifier };
            _mockParticipantRepository.Setup(x => x.GetAsyncByIdentifier(model.identifier)).ReturnsAsync(participant);

            // Act
            var result = await _controller.CreateParticipant(model);

            // Assert
            var conflictResult = Assert.IsType<ConflictObjectResult>(result);
            var response = Assert.IsType<StatusMessageDto>(conflictResult.Value);
            Assert.Equal(Resources.Resources.CMSParticipantPostAlreadyExistsMessage, response.message);
        }

        [Fact]
        public async Task CreateParticipant_ReturnsInternalServerError_WhenExceptionIsThrown()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            CreateParticipantDto model = new CreateParticipantDto { identifier = "1234567890" };
            _mockParticipantRepository.Setup(x => x.GetAsyncByIdentifier(model.identifier)).ThrowsAsync(new Exception());

            // Act
            var result = await _controller.CreateParticipant(model);

            // Assert
            var statusCodeResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, statusCodeResult.StatusCode);
        }

        [Fact]
        public async Task CreateBulkParticipants_ReturnsBadRequest_WhenNoFileDataIsProvided()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            var fileContent = "participant1,participant2,participant3";
            var csvFile = new MemoryStream(Encoding.UTF8.GetBytes(fileContent));
            _formFileMock.SetupGet(f => f.FileName).Returns("test.csv");
            _formFileMock.Setup(f => f.CopyToAsync(It.IsAny<Stream>(), CancellationToken.None))
                .Returns((Stream destination, CancellationToken token) => csvFile.CopyToAsync(destination, token));
            _mockParticipantRepository.Setup(s => s.GetAsyncByIdentifier(It.IsAny<string>())).ReturnsAsync((Participant)null);
            _formFileMock.Setup(f => f.OpenReadStream())
                .Returns(() => csvFile);

            // Act
            var result = await _controller.CreateBulkParticipants(_formFileMock.Object);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            var value = Assert.IsType<StatusMessageDto>(badRequestResult.Value);
            Assert.Equal(Resources.Resources.CMSBulkParticipantPostFailureStatusCode, value?.status_code);
        }

        [Fact]
        public async Task CreateBulkParticipants_ReturnsOk_WhenAllParticipantsAreNew()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            var fileContent = "participant1,participant2,participant3\r\nparticipant1,participant2,participant3";
            var csvFile = new MemoryStream(Encoding.UTF8.GetBytes(fileContent));
            _formFileMock.SetupGet(f => f.FileName).Returns("test.csv");
            _formFileMock.Setup(f => f.CopyToAsync(It.IsAny<Stream>(), CancellationToken.None))
                .Returns((Stream destination, CancellationToken token) => csvFile.CopyToAsync(destination, token));
            _mockParticipantRepository.Setup(s => s.GetAsyncByIdentifier(It.IsAny<string>())).ReturnsAsync((Participant)null);
            _formFileMock.Setup(f => f.OpenReadStream())
                .Returns(() => csvFile);

            // Act
            var result = await _controller.CreateBulkParticipants(_formFileMock.Object);

            // Assert
            
            var okResult = Assert.IsType<OkObjectResult>(result);
            var value = Assert.IsType<ParticipantsDto>(okResult.Value);
            Assert.Equal(Resources.Resources.CMSBulkParticipantPostSuccessStatusCode, value?.status_code);
            Assert.Equal("participant1,participant2,participant3", value?.users);
            Assert.Equal(3, value?.total);
            Assert.Empty(value?.existing_users);
            Assert.Equal(0, value?.existing_total);
        }

        [Fact]
        public async Task CreateBulkParticipants_ReturnsInternalServerError_WhenServiceThrowsException()
        {
            if (_controller == null)
            {
                InitializeController();
            }

            // Act
            var result = await _controller.CreateBulkParticipants(_formFileMock.Object);

            // Assert
            var statusCodeResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, statusCodeResult.StatusCode);
        }

        [Fact]
        public async Task CreateBulkParticipantsFromStrings_ReturnsBadRequest_WhenPidsIsEmpty()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            var pids = "";

            // Act
            var result = await _controller.CreateBulkParticipantsFromStrings(pids);

            // Assert
            var badRequestObjectResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal(Resources.Resources.CMSBulkParticipantPostFailureStatusCode, badRequestObjectResult.Value.GetType().GetProperty("status_code").GetValue(badRequestObjectResult.Value, null));
        }

        [Fact]
        public async Task CreateBulkParticipantsFromStrings_ReturnsOkResult_WhenPidsIsNotEmpty()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            var pids = "pid1,pid2,pid3";

            _mockParticipantRepository.Setup(x => x.GetAsyncByIdentifier(It.IsAny<string>()))
                .ReturnsAsync((string identifier) => identifier == "pid1" ? new Participant() : null);

            _mockParticipantRepository.Setup(x => x.CreateAsync(It.IsAny<Participant>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.CreateBulkParticipantsFromStrings(pids);

            // Assert
            var okObjectResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal("PARTICIPANT_CREATION_SUCCESS", okObjectResult.Value.GetType().GetProperty("status_code").GetValue(okObjectResult.Value, null));
            Assert.Equal(2, okObjectResult.Value.GetType().GetProperty("total").GetValue(okObjectResult.Value, null));
            Assert.Equal(1, okObjectResult.Value.GetType().GetProperty("existing_total").GetValue(okObjectResult.Value, null));
            Assert.Equal("pid2,pid3", okObjectResult.Value.GetType().GetProperty("users").GetValue(okObjectResult.Value, null));
            Assert.Equal("pid1", okObjectResult.Value.GetType().GetProperty("existing_users").GetValue(okObjectResult.Value, null));
        }

        [Fact]
        public async Task CreateBulkParticipantsFromStrings_ReturnsInternalServerError_WhenServiceThrowsException()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            var pids = "pid1,pid2,pid3";

            _mockParticipantRepository.Setup(x => x.GetAsyncByIdentifier(It.IsAny<string>()))
                .ThrowsAsync(new Exception());

            // Act
            var result = await _controller.CreateBulkParticipantsFromStrings(pids);

            // Assert
            var statusCodeResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, statusCodeResult.StatusCode);
        }
    }
}