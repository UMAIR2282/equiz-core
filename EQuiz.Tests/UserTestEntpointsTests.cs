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
        private AudioFilesService _audioFilesService;
        private TestsService _testsService;
        private Mock<ILogger<UserTestController>> _loggerMock;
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

            _testsService = new TestsService(_mockTestRepository.Object, _mockUserTestRepository.Object, _mockParticipantTestRepository.Object, _audioFilesService);
            _loggerMock = new Mock<ILogger<UserTestController>>();
            _mockHostingEnvironment = new Mock<Microsoft.AspNetCore.Hosting.IHostingEnvironment>();
            _mockHostingEnvironment.Setup(x => x.ContentRootPath).Returns("testpath");
            _audioFileProcessor = new AudioFilesProcessor(_mockHostingEnvironment.Object, mockAudioLogger.Object, _audioFilesService);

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
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "testToken";
            var test = new Test { Id = "1", token = token };
            var userTestQuestions = new List<UserTestQuestion> { new UserTestQuestion { Id = "1" } };
            var additionalDetails = new AdditionalDetails { isRandomizeQuestions = true };
            var userTest = new UserTest { token = token, UserId = _userId, TestId = test.Id, questions = userTestQuestions, additionalDetails = additionalDetails };

            _mockUserTestRepository.Setup(s => s.GetAsyncByToken(token, _userId)).ReturnsAsync(userTest);

            // Act
            var result = await _controller.GetTest(token);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var model = Assert.IsAssignableFrom<FrontEndTestDetailDto>(okResult.Value);
            Assert.Equal(userTest?.token, model?.test?.token);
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
            var model = Assert.IsAssignableFrom<FrontEndTestDetailDto>(notFoundResult.Value);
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

        [Fact]
        public async Task GetTestDetails_ReturnsUserTest_WhenUserTestExists()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            var token = "token";
            var test = new Test { Id = "1", token = token };
            var userTestQuestions = new List<UserTestQuestion> { new UserTestQuestion { Id = "1" } };
            var additionalDetails = new AdditionalDetails { isRandomizeQuestions = true };
            var userTest = new UserTest { token = token, UserId = _userId, TestId = test.Id, questions = userTestQuestions, additionalDetails = additionalDetails };
            _mockUserTestRepository.Setup(x => x.GetAsyncByToken(token, _userId)).ReturnsAsync(userTest);
            _mockUserTestRepository.Setup(x => x.UpsertTestAsync(userTest)).ReturnsAsync(userTest.Id);

            // Act
            var result = await _controller.GetTestDetails(token, _userId);

            // Assert
            Assert.Equal(userTest, result);
            _mockUserTestRepository.Verify(x => x.GetAsyncByToken(token, _userId), Times.Once);
        }

        [Fact]
        public async Task GetTestDetails_ReturnsNull_WhenTestDoesNotExist()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            var token = "token";
            _mockUserTestRepository.Setup(x => x.GetAsyncByToken(token, _userId)).ReturnsAsync(null as UserTest);

            // Act
            var result = await _controller.GetTestDetails(token, _userId);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task GetTestResponse_ReturnsOkResult_WithTestDetailsDto_WhenUserTestExists()
        {
            // Arrange
            string token = "test_token";
            if (_controller == null)
            {
                InitializeController();
            }
            var test = new Test { Id = "1", token = token };
            var userTestQuestions = new List<UserTestQuestion> { new UserTestQuestion { Id = "1" } };
            var additionalDetails = new AdditionalDetails { isRandomizeQuestions = true };
            var userTest = new UserTest { token = token, UserId = _userId, TestId = test.Id, questions = userTestQuestions, additionalDetails = additionalDetails };

            // Arrange
            _mockUserTestRepository.Setup(x => x.GetAsyncByToken(token, _userId)).ReturnsAsync(userTest);

            // Act
            var result = await _controller.GetTestResponse(token);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var testDetailDto = Assert.IsType<UserTestDetailDto>(okResult.Value);
            Assert.NotNull(testDetailDto?.response);
            Assert.Equal(Resources.Resources.FrontendResponseGetSuccessCode, testDetailDto.status_code);
        }

        [Fact]
        public async Task GetTestResponse_ReturnsNotFoundResult_WithTestDetailsDto_WhenUserTestDoesNotExist()
        {
            // Arrange
            string token = "test_token";
            if (_controller == null)
            {
                InitializeController();
            }

            _mockUserTestRepository.Setup(m => m.GetAsyncByToken(token, _userId)).ReturnsAsync(null as UserTest);

            // Act
            var result = await _controller.GetTestResponse(token);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            var testDetailDto = Assert.IsType<UserTestDetailDto>(notFoundResult.Value);
            Assert.Equal(Resources.Resources.FrontendResponseGetFailureCode, testDetailDto.status_code);
            Assert.NotNull(testDetailDto.serverDateTime);
        }

        [Fact]
        public async Task GetTestResponse_ReturnsInternalServerError_WhenExceptionIsThrown()
        {
            // Arrange
            string token = "test_token";
            if (_controller == null)
            {
                InitializeController();
            }

            _mockUserTestRepository.Setup(m => m.GetAsyncByToken(token, _userId)).ThrowsAsync(new Exception("Test exception"));

            // Act
            var result = await _controller.GetTestResponse(token);

            // Assert
            var statusCodeResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, statusCodeResult.StatusCode);
        }

        [Fact]
        public async Task CreateTest_ReturnsFailure_WhenUserTestIsNull()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "some_token";
            //UserTest userTest = null;

            var questions = new List<UserTestQuestion> { new UserTestQuestion { sequenceId= 1,
                promptEn="English Prompt - Selector",
                promptJa="English Prompt - Selector",
                isRequired= true,
                score= 20,
                interfaceTag=InterfaceTags.Selector,
                wordItem=new WordItem{ sequenceId=1, name="Salary", fileName="Salary.mp4"}
            } };
            var additionalDetails = new AdditionalDetails { isRandomizeQuestions = true };

            UserTest userTest = new UserTest
            {
                name = "Test 1",
                token = token,
                lastModifiedDate = DateTime.Now,
                additionalDetails = additionalDetails,
                questions = questions
            };

            // Act
            var result = await _controller.CreateResponse(token, userTest);

            // Assert
            Assert.IsType<OkObjectResult>(result);
            var okResult = result as OkObjectResult;
            var responseDto = okResult.Value as UserTestDetailDto;
            Assert.Equal(Resources.Resources.FrontendResponsePostFailureMessage, responseDto.message);
            Assert.Equal(Resources.Resources.FrontendResponsePostFailureCode, responseDto.status_code);
        }

        [Fact]
        public async Task UserTest_Stringify_Test()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "some_token";
            //UserTest userTest = null;

            var questions = new List<UserTestQuestion> { new UserTestQuestion { sequenceId= 1,
                promptEn="English Prompt - Selector",
                promptJa="English Prompt - Selector",
                isRequired= true,
                score= 20,
                interfaceTag=InterfaceTags.Selector,
                wordItem=new WordItem{ sequenceId=1, name="Salary", fileName="Salary.mp4"}
            } };
            var additionalDetails = new AdditionalDetails { isRandomizeQuestions = true };

            UserTest response = new UserTest
            {
                name = "Test 1",
                token = token,
                lastModifiedDate = DateTime.Now,
                additionalDetails = additionalDetails,
                questions = questions
            };

            // Act
            string log = "HttpPost frontend/response Token:: " + token + " ::Response:: " + response;


            // Assert
            Assert.NotNull(log);
            Assert.Equal(672, log.Length);
        }

        [Fact]
        public async Task CreateTest_ReturnsFailure_WhenUserTestTokenIsNull()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "some_token";
            UserTest userTest = new UserTest { token = null };

            // Act
            var result = await _controller.CreateResponse(token, userTest);

            // Assert
            Assert.IsType<OkObjectResult>(result);
            var okResult = result as OkObjectResult;
            var responseDto = okResult.Value as UserTestDetailDto;
            Assert.Equal(Resources.Resources.FrontendResponsePostFailureMessage, responseDto.message);
            Assert.Equal(Resources.Resources.FrontendResponsePostFailureCode, responseDto.status_code);
        }

        [Fact]
        public async Task CreateTest_ReturnsFailure_WhenUserTestQuestionsAreNull()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "some_token";
            UserTest userTest = new UserTest { token = "some_token", questions = null };

            // Act
            var result = await _controller.CreateResponse(token, userTest);

            // Assert
            Assert.IsType<OkObjectResult>(result);
            var okResult = result as OkObjectResult;
            var responseDto = okResult.Value as UserTestDetailDto;
            Assert.Equal(Resources.Resources.FrontendResponsePostFailureMessage, responseDto.message);
            Assert.Equal(Resources.Resources.FrontendResponsePostFailureCode, responseDto.status_code);

        }

        [Fact]
        public async Task CreateTest_ReturnsFailure_WhenUserTestResponseIsNull()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "some_token";
            UserTest response = new UserTest { token = token, questions = new List<UserTestQuestion>() };
            _mockUserTestRepository.Setup(x => x.GetAsyncByToken(token, _userId)).ReturnsAsync((UserTest)null);

            // Act
            var result = await _controller.CreateResponse(token, response);

            // Assert
            Assert.IsType<OkObjectResult>(result);
            var okResult = result as OkObjectResult;
            var responseDto = okResult.Value as UserTestDetailDto;
            Assert.Equal(Resources.Resources.FrontendResponsePostFailureMessage, responseDto.message);
            Assert.Equal(Resources.Resources.FrontendResponsePostFailureCode, responseDto.status_code);
        }

        [Fact]
        public async Task CreateTest_ReturnsFailure_WhenUserTestResponseQuestionCountIsZero()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "some_token";
            UserTest response = new UserTest { token = token, questions = new List<UserTestQuestion>() };
            _mockUserTestRepository.Setup(x => x.GetAsyncByToken(token, _userId)).ReturnsAsync(new UserTest { questions = new List<UserTestQuestion>() });

            // Act
            var result = await _controller.CreateResponse(token, response);

            // Assert
            Assert.IsType<OkObjectResult>(result);
            var okResult = result as OkObjectResult;
            var responseDto = okResult.Value as UserTestDetailDto;
            Assert.Equal(Resources.Resources.FrontendResponsePostFailureMessage, responseDto.message);
            Assert.Equal(Resources.Resources.FrontendResponsePostFailureCode, responseDto.status_code);
        }

        [Fact]
        public async Task CreateTest_ReturnsOkObjectResult_WhenResponseIsFinished()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            var token = "test-token";

            var response = new UserTest
            {
                token = token,
                UserId = _userId,
                questions = new List<UserTestQuestion>
                    {
                        new UserTestQuestion
                        {
                            sequenceId = 1,
                            answer = "1"
                        },
                        new UserTestQuestion
                        {
                            sequenceId = 2,
                            answer = "2"
                        }
                    },
                isFinished = true
            };

            var usertest = new UserTest
            {
                token = token,
                UserId = _userId,
                questions = new List<UserTestQuestion>
                    {
                        new UserTestQuestion
                        {
                            sequenceId = 1,
                            answer = "2"
                        },
                        new UserTestQuestion
                        {
                            sequenceId = 2,
                            answer = "1"
                        }
                    }
            };

            _mockUserTestRepository.Setup(s => s.GetAsyncByToken(token, _userId)).ReturnsAsync(usertest);

            // Act
            var result = await _controller.CreateResponse(token, response);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var userTestDto = Assert.IsType<UserTestDetailDto>(okResult.Value);

            Assert.NotNull(userTestDto.serverDateTime);
            Assert.Equal(usertest, userTestDto.response);
            Assert.Equal(Resources.Resources.FrontendResponsePostSuccessCode, userTestDto.status_code);

            _mockUserTestRepository.Verify(s => s.UpsertTestAsync(response), Times.Once);
        }

        [Fact]
        public async Task CreateTest_ReturnsInternalServerError_WhenExceptionOccurs()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "testToken";
            UserTest response = new UserTest
            {
                token = token,
                questions = new List<UserTestQuestion>()
            };
            _mockUserTestRepository.Setup(x => x.GetAsyncByToken(token, _userId)).ThrowsAsync(new Exception());

            // Act
            var result = await _controller.CreateResponse(token, response);

            // Assert
            var statusCodeResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, statusCodeResult.StatusCode);
        }

        [Fact]
        public async Task UpdateTest_Success()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "test-token";
            UserTest userTest = new UserTest
            {
                token = token,
                UserId = _userId,
                questions = new List<UserTestQuestion> {
                    new UserTestQuestion {
                        Id = "1",
                        answer = "1",
                        sequenceId=1
                    }
                },
                isFinished = true
            };
            UserTest existingUserTest = new UserTest
            {
                token = token,
                UserId = _userId,
                questions = new List<UserTestQuestion> {
                    new UserTestQuestion {
                        Id = "1",
                        answer = "2",
                        sequenceId=1
                    }
                },
                isFinished = false
            };
            var questionResponses = new List<QuestionResponse> { new QuestionResponse { randomizedSequenceId= 1,
                answer= "c",
                interfaceTag="Selector",
            } };
            Root root = new Root
            {
                isFinished = true,
                questionResponses = questionResponses,
            };
            _mockUserTestRepository.Setup(s => s.GetAsyncByToken(token, _userId)).ReturnsAsync(existingUserTest);
            _mockUserTestRepository.Setup(s => s.UpsertTestAsync(It.IsAny<UserTest>())).ReturnsAsync(token);

            // Act
            var result = await _controller.UpdateResponse(token, root);
            //var result = await _controller.UpdateTest(token, userTest);

            // Assert
            Assert.IsType<OkObjectResult>(result);
            var okResult = result as OkObjectResult;
            var userTestDetailDto = okResult.Value as UserTestDetailDto;
            Assert.NotNull(userTestDetailDto);
            //Assert.Equal(existingUserTest, userTestDetailDto.response);
            Assert.Equal(Resources.Resources.FrontendResponsePutSuccessCode, userTestDetailDto.status_code);
        }

        [Fact]
        public async Task UpdateTest_TestNotFound()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "test-token";
            UserTest userTest = new UserTest
            {
                token = token,
                UserId = _userId,
                questions = new List<UserTestQuestion> {
                    new UserTestQuestion {
                        Id = "1",
                        sequenceId = 1,
                        answer = "1"
                    }
                }
            };
            var questionResponses = new List<QuestionResponse> { new QuestionResponse { randomizedSequenceId= 1,
                answer= "c",
                interfaceTag="Selector",
            } };
            Root root = new Root
            {
                isFinished = true,
                questionResponses = questionResponses,
            };
            _mockUserTestRepository.Setup(s => s.GetAsyncByToken(token, _userId)).ReturnsAsync((UserTest)null);

            // Act
            var result = await _controller.UpdateResponse(token, root);

            // Assert
            Assert.IsType<OkObjectResult>(result);
            var okResult = result as OkObjectResult;
            var userTestDetailDto = okResult.Value as UserTestDetailDto;
            Assert.NotNull(userTestDetailDto);
            Assert.Equal(Resources.Resources.FrontendResponsePutFailureCode, userTestDetailDto.status_code);
            Assert.Equal(Resources.Resources.FrontendResponsePutFailureMessage, userTestDetailDto.message);
        }

        [Fact]
        public async Task UpdateTest_EmptyToken_ReturnsFailure()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "";
            Root response = new Root();

            // Act
            var result = await _controller.UpdateResponse(token, response);

            // Assert
            var badRequestResult = Assert.IsType<OkObjectResult>(result);
            var responseDto = Assert.IsType<UserTestDetailDto>(badRequestResult.Value);
            Assert.Equal(Resources.Resources.FrontendResponsePutFailureMessage, responseDto.message);
            Assert.Equal(Resources.Resources.FrontendResponsePutFailureCode, responseDto.status_code);
        }


        [Fact]
        public async Task UpdateTest_NullResponse_ReturnsPostFailureResponse()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "someToken";


            var questionResponses = new List<QuestionResponse> { new QuestionResponse { randomizedSequenceId= 1,
                answer= "c",
                interfaceTag="Selector",
            } };
            Root response = null;

            var test = new Test { Id = "1", token = token };
            var userTestQuestions = new List<UserTestQuestion> { new UserTestQuestion { Id = "1", sequenceId = 1, interfaceTag = InterfaceTags.Selector, wordItem = new WordItem { sequenceId = 1, fileName = "salary.mp4", name = "calary" } } };
            var additionalDetails = new AdditionalDetails { isRandomizeQuestions = true };
            var userTest = new UserTest { token = token, UserId = _userId, TestId = test.Id, questions = userTestQuestions, additionalDetails = additionalDetails };

            _mockUserTestRepository.Setup(s => s.GetAsyncByToken(token, _userId)).ReturnsAsync(userTest);

            // Act
            var result = await _controller.UpdateResponse(token, response);

            // Assert
            var okObjectResult = Assert.IsType<OkObjectResult>(result);
            var userTestDetailDto = Assert.IsType<UserTestDetailDto>(okObjectResult.Value);
            Assert.Equal(Resources.Resources.FrontendResponsePutFailureMessage, userTestDetailDto.message);
            Assert.Equal(Resources.Resources.FrontendResponsePutFailureCode, userTestDetailDto.status_code);
            Assert.NotNull(userTestDetailDto.serverDateTime);
        }

        [Fact]
        public async Task UpdateTestFields_ValidInput_ShouldReturnOkWithToken()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            var token = "someToken";
            var test = new UserTest
            {
                token = token,
                UserId = _userId,
                questions = new List<UserTestQuestion> {
                    new UserTestQuestion {
                        Id = "1",
                        sequenceId = 1,
                        answer = "1"
                    }
                }
            };
            _mockUserTestRepository.Setup(s => s.GetAsyncByToken(token, _userId))
                            .ReturnsAsync(new UserTest
                            {
                                token = token,
                                UserId = _userId,
                                questions = new List<UserTestQuestion> {
                                    new UserTestQuestion {
                                        Id = "1",
                                        sequenceId = 1,
                                        answer = "1"
                                    }
                                }
                            });
            var questionResponses = new List<QuestionResponse> { new QuestionResponse { randomizedSequenceId= 1,
                answer= "c",
                interfaceTag="Selector",
            } };
            Root root = new Root
            {
                isFinished = true,
                questionResponses = questionResponses,
            };
            _mockUserTestRepository.Setup(s => s.UpdateTestQuestion(It.IsAny<UserTest>()))
                            .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.UpdateTestFields(root, token) as ObjectResult;

            // Assert
            Assert.NotNull(result);
            Assert.Equal(200, result.StatusCode);
            Assert.IsType<UserTestDetailDto>(result.Value);
            var dto = result.Value as UserTestDetailDto;
            
            Assert.Equal(Resources.Resources.FrontendResponsePatchSuccessCode, dto.status_code);
            _mockUserTestRepository.Verify(s => s.UpdateTestQuestion(It.IsAny<UserTest>()), Times.Once);
        }

        [Fact]
        public async Task UpdateTestFields_NullInput_ShouldReturnOkWithToken()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            Root test = null;
            var token = "someToken";

            _mockUserTestRepository.Setup(s => s.GetAsyncByToken(token, _userId))
                            .ReturnsAsync(new UserTest { /* ... */ });
            _mockUserTestRepository.Setup(s => s.UpdateTestQuestion(It.IsAny<UserTest>()))
                            .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.UpdateTestFields(test, token) as ObjectResult;

            // Assert
            Assert.NotNull(result);
            Assert.Equal(200, result.StatusCode);
            Assert.IsType<UserTestDetailDto>(result.Value);
            var dto = result.Value as UserTestDetailDto;
            Assert.Equal(token, dto.token);
            Assert.Equal(Resources.Resources.FrontendResponsePatchFailureCode, dto.status_code);
            _mockUserTestRepository.Verify(s => s.UpdateTestQuestion(It.IsAny<UserTest>()), Times.Never);
        }

        [Fact]
        public async Task UpdateTestFields__ReturnsInternalServerError_WhenExceptionOccurs()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            var questionResponses = new List<QuestionResponse> { new QuestionResponse { randomizedSequenceId= 1,
                answer= "c",
                interfaceTag="Selector",
            } };
            Root root = new Root
            {
                isFinished = true,
                questionResponses = questionResponses,
            };
            string token = "testToken";



            // Assert
            _mockUserTestRepository.Setup(x => x.GetAsyncByToken(token, _userId)).ThrowsAsync(new Exception());

            // Act
            var result = await _controller.UpdateTestFields(root, token);

            // Assert
            var statusCodeResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, statusCodeResult.StatusCode);
        }

        [Fact]
        public async Task ResponseHistory_ValidInput_ShouldReturnOkWithResponse()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            var tests = new List<UserTest>();
            tests.Add(new UserTest() { isFinished = false, questions = new List<UserTestQuestion>() });
            tests.Add(new UserTest() { isFinished = true, questions = new List<UserTestQuestion>() });
            _mockUserTestRepository.Setup(s => s.GetAsyncByUser(It.IsAny<string>()))
                            .ReturnsAsync(tests);

            // Act
            var result = await _controller.ResponseHistory();

            // Assert
            Assert.NotNull(result);
            var okObjectResult = Assert.IsType<OkObjectResult>(result);
            var dto = Assert.IsType<UserTestDetailDto>(okObjectResult.Value);
            Assert.NotNull(dto.response);
            Assert.Equal(Resources.Resources.FrontendResponseHistoryGetSuccessCode, dto.status_code);
            _mockUserTestRepository.Verify(s => s.GetAsyncByUser(It.IsAny<string>()), Times.Once);
        }

        [Fact]
        public async Task ResponseHistory_NullResults_ShouldReturnFailure()
        {
            if (_controller == null)
            {
                InitializeController();
            }
            // Arrange
            var tests = new List<UserTest>();
            _mockUserTestRepository.Setup(s => s.GetAsyncByUser(It.IsAny<string>()))
                            .ReturnsAsync(tests);

            // Act
            var result = await _controller.ResponseHistory();

            // Assert
            Assert.NotNull(result);
            var okObjectResult = Assert.IsType<OkObjectResult>(result);
            var dto = Assert.IsType<UserTestDetailDto>(okObjectResult.Value);
            Assert.NotNull(dto.message);
            Assert.Equal(Resources.Resources.FrontendResponseHistoryGetFailureCode, dto.status_code);
            _mockUserTestRepository.Verify(s => s.GetAsyncByUser(It.IsAny<string>()), Times.Once);
        }
    }
}