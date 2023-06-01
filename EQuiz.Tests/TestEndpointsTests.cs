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
    public class TestEndpointTests
    {
        private Mock<IRepositoryAudioFiles<AudioFiles>> _mockAudioFilesRepository;
        private Mock<IRepositoryUserTest<UserTest>> _mockUserTestRepository;
        private Mock<IRepositoryTest<Test>> _mockTestRepository;
        private Mock<IRepositoryParticipantTest<ParticipantTestViewModal>> _mockParticipantTestRepository;

        private TestsService _testsService;
        private AudioFilesService _audioFilesService;
        private ILogger<TestController> _logger;
        private Mock<Microsoft.AspNetCore.Hosting.IHostingEnvironment> _mockHostingEnvironment;
        private AudioFilesProcessor _audioFileProcessor;
        private TestController _testController;

        private IHttpContextAccessor _httpContextAccessor;
        private readonly string _userId = "user123";

        public void InitializeController()
        {
            ConfigFile.AudioRootFolder = "audiopath";
            var claims = new List<Claim>()
            {
                new Claim(ClaimTypes.NameIdentifier, _userId)
            };
            var identity = new ClaimsIdentity(claims);
            var principal = new ClaimsPrincipal(identity);
            var mockLogger = new Mock<ILogger<TestController>>();
            var mockAudioLogger = new Mock<ILogger<AudioFilesProcessor>>();
            

            _mockUserTestRepository = new Mock<IRepositoryUserTest<UserTest>>();
            _mockTestRepository = new Mock<IRepositoryTest<Test>>();
            _mockParticipantTestRepository = new Mock<IRepositoryParticipantTest<ParticipantTestViewModal>>();
            _mockHostingEnvironment = new Mock<Microsoft.AspNetCore.Hosting.IHostingEnvironment>();

            _mockHostingEnvironment.Setup(x => x.ContentRootPath).Returns("testpath");

            _mockAudioFilesRepository = new Mock<IRepositoryAudioFiles<AudioFiles>>();
            _audioFilesService = new AudioFilesService(_mockAudioFilesRepository.Object);

            _testsService = new TestsService(_mockTestRepository.Object, _mockUserTestRepository.Object, _mockParticipantTestRepository.Object, _audioFilesService);
            _logger = mockLogger.Object;
            _httpContextAccessor = new HttpContextAccessor();

            _audioFileProcessor = new AudioFilesProcessor(_mockHostingEnvironment.Object, mockAudioLogger.Object, _audioFilesService);
            _testController = new TestController(_testsService, _logger, _mockHostingEnvironment.Object, _audioFileProcessor, _audioFilesService);
            _testController.ControllerContext.HttpContext = new DefaultHttpContext() { User = principal };
            _httpContextAccessor.HttpContext = new DefaultHttpContext() { User = principal };
        }

        [Fact]
        public async Task GetAllTest_ReturnsSuccessResult_WhenTestsExist()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            var tests = new List<Test>
                {
                    new Test { name = "Test 1", token = "token1", lastModifiedDate = DateTime.UtcNow },
                    new Test { name = "Test 2", token = "token2", lastModifiedDate = DateTime.UtcNow },
                    new Test { name = "Test 3", token = "token3", lastModifiedDate = DateTime.UtcNow },
                };
            _mockTestRepository.Setup(x => x.GetAsyncByUser(_userId)).ReturnsAsync(tests);

            // Act
            var result = await _testController?.GetAllTest() as OkObjectResult;
            var responseData = result?.Value as TestsDto;

            // Assert
            Assert.Equal(Resources.Resources.CMSTestGetSuccessCode, responseData?.status_code);
            Assert.NotNull(responseData?.tests);
            Assert.Equal(tests.Count, responseData?.tests?.Count);

            var testViewModels = responseData?.tests;
            for (int i = 0; i < testViewModels?.Count; i++)
            {
                var expectedTest = tests[i];
                var actualTest = testViewModels[i];
                Assert.Equal(expectedTest.name, actualTest.name);
                Assert.Equal(expectedTest.token, actualTest.token);
                Assert.Equal(expectedTest.lastModifiedDate, actualTest.lastModifiedDate);
            }
        }

        [Fact]
        public async Task GetAllTest_ReturnsFailureResult_WhenNoTestsExist()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            List<Test> tests = null;
            _mockTestRepository.Setup(x => x.GetAsyncByUser(_userId)).ReturnsAsync(tests);

            // Act
            var result = await _testController.GetAllTest() as OkObjectResult;
            var responseData = result.Value as TestsDto;

            // Assert
            Assert.Equal(Resources.Resources.CMSTestGetFailureCode, responseData.status_code.ToString());
            Assert.Equal(Resources.Resources.CMSTestGetFailureMessage, responseData.message.ToString());
        }

        [Fact]
        public async Task GetAllTest_ReturnsInternalServerError_WhenServiceThrowsException()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            _mockTestRepository.Setup(x => x.GetAsyncByUser(_userId)).ThrowsAsync(new Exception("Test Exception"));

            // Act
            var result = await _testController.GetAllTest() as ObjectResult;

            // Assert
            Assert.Equal(StatusCodes.Status500InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetTestDetails_WithValidToken_ReturnsOk()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "valid_token";

            var questions = new List<Question> { new Question { Id = "1" } };
            var additionalDetails = new AdditionalDetails { isRandomizeQuestions = true };


            var test = new Test
            {
                name = "Test 1",
                token = "valid_token",
                lastModifiedDate = DateTime.Now
            };

            _mockTestRepository.Setup(x => x.GetAsyncByToken(token, _userId))
                .ReturnsAsync(test);

            // Act
            var result = await _testController.GetTestDetails(token);

            // Assert
            var okObjectResult = Assert.IsType<OkObjectResult>(result);
            var model = Assert.IsAssignableFrom<TestDetailDto>(okObjectResult.Value);
            Assert.Equal(test.name, model?.test?.name);
            Assert.Equal(test.token, model?.test?.token);
            Assert.Equal(test.lastModifiedDate, model?.test?.lastModifiedDate);
            Assert.Equal(Resources.Resources.CMSTestDetailsGetSuccessCode, model?.status_code);
        }

        [Fact]
        public async Task GetTestDetails_WithInvalidToken_ReturnsNotFound()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "invalid_token";
            string userId = "user_id";

            _mockTestRepository.Setup(x => x.GetAsyncByToken(token, userId))
                .ReturnsAsync(null as Test);

            // Act
            var result = await _testController.GetTestDetails(token);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            var value = Assert.IsAssignableFrom<TestDetailDto>(notFoundResult.Value);
            Assert.Equal(Resources.Resources.CMSTestDetailsGetFailureCode, value?.status_code);
        }

        [Fact]
        public async Task GetTestDetails_WithException_ReturnsInternalServerError()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "valid_token";

            _mockTestRepository.Setup(x => x.GetAsyncByToken(token, _userId))
                .ThrowsAsync(new Exception("Test Exception"));

            // Act
            var result = await _testController.GetTestDetails(token);

            // Assert
            var statusCodeResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, statusCodeResult.StatusCode);
        }

        [Fact]
        public async Task CheckTestExists_ReturnsOk_WhenTestExists()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            var token = "test_token";
            ConfigFile.ResourcesRootFolder = "testResultsRootFolderPath";
            ConfigFile.AudioRootFolder = "testResultsFolderPath";
            ConfigFile.eQuizAPIBase = "eQuizAPIBasePath";

            //Path.Combine(ConfigFile.eQuizAPIBase, ConfigFile.ResourcesRootFolder, ConfigFile.AudioRootFolder);
            var test = new Test { Id = "test_id" };
            _mockTestRepository.Setup(x => x.GetAsyncByToken(token)).ReturnsAsync(test);

            // Act
            var result = await _testController.CheckTestExists(token);

            // Assert
            Assert.IsType<OkResult>(result);
        }

        [Fact]
        public async Task CheckTestExists_ReturnsNotFound_WhenTestDoesNotExist()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            var token = "test_token";
            _mockTestRepository.Setup(x => x.GetAsyncByToken(token, _userId)).ReturnsAsync(null as Test);

            // Act
            var result = await _testController.CheckTestExists(token);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task CheckTestExists_ReturnsNotFound_WhenTestIdIsNull()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            var token = "test_token";
            var test = new Test();
            _mockTestRepository.Setup(x => x.GetAsyncByToken(token, _userId)).ReturnsAsync(test);

            // Act
            var result = await _testController.CheckTestExists(token);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task CreateTest_ValidTest_ReturnsOk()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            var test = new Test
            {
                token = "testToken",
                questions = new List<Question>
            {
                new Question { promptEn = "Question1" },
                new Question { promptEn = "Question2" }
            }
            };
            var testId = "test123";
            _mockTestRepository.Setup(x => x.UpsertTestAsync(test)).ReturnsAsync(testId);
            _mockTestRepository.Setup(x => x.GetAsyncByToken(test.token, _userId)).ReturnsAsync(test);

            //_audioFileProcessor.Setup(p => p.DeleteDirectory(It.IsAny<string>()));

            //_audioFileProcessor.Setup(p => p.ProccessQuestions(It.IsAny<List<Question>>(), It.IsAny<string>()));

            var expected = new TestDetailDto
            {
                token = test.token,
                status_code = Resources.Resources.CMSTestPostSuccessCode
            };

            // Act
            var result = await _testController.CreateTest(test);

            // Assert
            var okObjectResult = Assert.IsType<OkObjectResult>(result);
            var actual = okObjectResult.Value as TestDetailDto;
            Assert.Equal(expected?.status_code, actual?.status_code);
            Assert.Equal(expected?.token, actual?.token);
        }

        [Fact]
        public async Task CreateTest_NullTest_ReturnsOk()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            Test test = null;
            var expected = new TestDetailDto
            {
                token = null,
                status_code = Resources.Resources.CMSTestPostFailureCode
            };

            _mockTestRepository.Setup(x => x.GetAsyncByToken(It.IsAny<string>(), _userId)).ReturnsAsync(null as Test);

            // Act
            var result = await _testController.CreateTest(test);

            // Assert
            var okObjectResult = Assert.IsType<OkObjectResult>(result);
            var actual = okObjectResult.Value as TestDetailDto;
            Assert.Equal(expected?.status_code, actual?.status_code);
            Assert.Null(actual?.token);
        }

        [Fact]
        public async Task CreateTest_NullToken_ReturnsOk()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            var test = new Test
            {
                token = null,
                questions = new List<Question>
                {
                    new Question { promptEn = "Question1" },
                    new Question { promptEn = "Question2" }
                }
            };
            var expected = new TestDetailDto
            {
                token = null,
                status_code = Resources.Resources.CMSTestPostFailureCode
            };

            // Act
            var result = await _testController.CreateTest(test);

            // Assert
            var okObjectResult = Assert.IsType<OkObjectResult>(result);
            var actual = okObjectResult.Value as TestDetailDto;
            Assert.Equal(expected?.status_code, actual?.status_code);
            Assert.Null(actual?.token);
        }

        [Fact]
        public async Task CreateTest_QuestionsWithEmptyId_IdsGenerated()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            Test test = new Test()
            {
                token = "test_token",
                questions = new List<Question>()
                    {
                        new Question() { promptEn = "Question 1", Id = "" },
                        new Question() { promptEn = "Question 2", Id = "" },
                        new Question() { promptEn = "Question 3", Id = "" }
                    }
            };
            _mockTestRepository.Setup(s => s.UpsertTestAsync(It.IsAny<Test>())).ReturnsAsync("test_id");
            _mockTestRepository.Setup(x => x.GetAsyncByToken(test.token, _userId)).ReturnsAsync(test);

            // Act
            var result = await _testController.CreateTest(test) as OkObjectResult;

            // Assert
            _mockTestRepository.Verify(s => s.UpsertTestAsync(It.Is<Test>(t => t.questions.FindIndex(q => !string.IsNullOrEmpty(q.Id)) >= 0)), Times.Once);

            var responseObject = result?.Value as TestDetailDto;
            Assert.Equal("test_token", responseObject?.token);
            Assert.Equal(Resources.Resources.CMSTestPostSuccessCode, responseObject?.status_code);
        }

        [Fact]
        public async Task UpdateTest_WithValidTest_ReturnsOkResult()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            ConfigFile.ResourcesRootFolder = "testResultsRootFolderPath";
            ConfigFile.AudioRootFolder = "testResultsFolderPath";
            ConfigFile.eQuizAPIBase = "eQuizAPIBasePath";
            var test = new Test
            {
                Id = "testId",
                token = "valid_token",
                questions = new List<Question>
                    {
                        new Question { Id = "1", promptEn = "Question 1" },
                        new Question { Id = "2", promptEn = "Question 2" }
                    }
            };

            _mockTestRepository.Setup(x => x.UpsertTestAsync(test)).ReturnsAsync("testId");
            _mockTestRepository.Setup(x => x.GetAsyncByToken("valid_token", _userId)).ReturnsAsync(test);
            _mockTestRepository.Setup(x => x.GetAsyncByToken("valid_token")).ReturnsAsync(test);

            // Act
            var result = await _testController.UpdateTest(test, test.token);

            // Assert
            var okObjectResult = Assert.IsType<OkObjectResult>(result);
            var value = okObjectResult?.Value as TestDetailDto;
            Assert.Equal(Resources.Resources.CMSTestPutSuccessCode, value?.status_code);
            Assert.Equal("valid_token", value?.token);
        }

        [Fact]
        public async Task UpdateTest_WithNullTest_ReturnsOkResultWithFailureCode()
        {
            if (_testController == null)
            {
                InitializeController();
            }

            // Act
            var result = await _testController.UpdateTest(null, null);

            // Assert
            var okObjectResult = Assert.IsType<OkObjectResult>(result);
            var value = okObjectResult?.Value as TestDetailDto;
            Assert.Equal(Resources.Resources.CMSTestPutFailureCode, value?.status_code);
        }

        [Fact]
        public async Task UpdateTest_WithNullToken_ReturnsOkResultWithFailureCode()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            var test = new Test { token = null };

            // Act
            var result = await _testController.UpdateTest(test, test.token);

            // Assert
            var okObjectResult = Assert.IsType<OkObjectResult>(result);
            var value = okObjectResult?.Value as TestDetailDto;
            Assert.Equal(Resources.Resources.CMSTestPutFailureCode, value?.status_code);
        }

        [Fact]
        public async Task UpdateTest_WithQuestionsWithNullId_AddsIdToQuestion()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            //ConfigFile.eQuizAPIBase, ConfigFile.ResourcesRootFolder, ConfigFile.AudioRootFolder
            ConfigFile.ResourcesRootFolder = "testResultsRootFolderPath";
            ConfigFile.AudioRootFolder = "testResultsFolderPath";
            ConfigFile.eQuizAPIBase = "eQuizAPIBasePath";
            var test = new Test
            {
                Id = "testId",
                token = "testToken",
                questions = new List<Question>
                    {
                        new Question { Id = null, promptEn = "Question 1" },
                        new Question { Id = null, promptEn = "Question 2" }
                    }
            };

            _mockTestRepository.Setup(x => x.UpsertTestAsync(test)).ReturnsAsync("testId");
            _mockTestRepository.Setup(x => x.GetAsyncByToken("testToken", _userId)).ReturnsAsync(test);
            _mockTestRepository.Setup(x => x.GetAsyncByToken("testToken")).ReturnsAsync(test);

            // Act
            var result = await _testController.UpdateTest(test, test.token);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var response = okResult.Value as TestDetailDto;
            Assert.Equal(Resources.Resources.CMSTestPutSuccessCode, response?.status_code);
            Assert.Equal("testToken", response?.token);
        }

        [Fact]
        public async Task UpdateTestFields_WithValidTestAndToken_CallsUpdateTestQuestionAndProccessQuestions()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            ConfigFile.ResourcesRootFolder = "testResultsRootFolderPath";
            ConfigFile.AudioRootFolder = "testResultsFolderPath";
            ConfigFile.eQuizAPIBase = "eQuizAPIBasePath";
            // Arrange
            var test = new Test { token = "token123", Id = "testId123", questions = new List<Question>() };
            var token = "token123";

            _mockTestRepository.Setup(x => x.UpdateAsync(test.Id, test));
            _mockTestRepository.Setup(x => x.UpdateTestQuestion(test));
            _mockTestRepository.Setup(x => x.GetMappedTestQuestion(test)).ReturnsAsync(test);
            _mockUserTestRepository.Setup(x => x.GetUserTestsCount(test.token)).ReturnsAsync(0);
            _mockAudioFilesRepository.Setup(x => x.GetAsyncByQuestion("testId123")).ReturnsAsync(new List<AudioFiles>());
            
            // Act
            var result = await _testController.UpdateTestFields(test, token);

            // Assert
            _mockTestRepository.Verify(m => m.UpdateAsync(test.Id, test), Times.Once);
        }

        [Fact]
        public async Task UpdateTestFields_WithNullTest_ReturnsFailureCode()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            Test test = null;
            var token = "token123";

            // Act
            var result = await _testController.UpdateTestFields(test, token);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var response = Assert.IsType<TestDetailDto>(okResult.Value);
            Assert.Equal("token123", response.token);
            Assert.Equal(Resources.Resources.CMSTestPatchFailureCode, response.status_code);
        }

        [Fact]
        public async Task UpdateTestFields_WithValidTestAndNullQuestions_DeletesDirectoryAndReturnsSuccessCode()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            var test = new Test { token = "token123", Id = "testId123", questions = null };
            var token = "token123";

            _mockTestRepository.Setup(x => x.UpdateTestQuestion(test));
            _mockTestRepository.Setup(m => m.GetAsyncByToken(test.token, It.IsAny<string>())).ReturnsAsync(test);

            // Act
            var result = await _testController.UpdateTestFields(test, token);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var response = Assert.IsType<TestDetailDto>(okResult.Value);
            Assert.Equal("token123", response.token);
            Assert.Equal(Resources.Resources.CMSTestPatchSuccessCode, response.status_code);
        }

        [Fact]
        public async Task UpdateTestFields_WithValidTestTokenAndQuestionsInDatabase_DeletesExistingAudioFilesAndProcessesNewFiles()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            var testToken = "testToken";
            var test = new Test
            {
                token = testToken,
                questions = new List<Question>
                {
                    new Question { Id = "question1", wordItem = new WordItem() {fileName = "audio1.mp3", audioClip = "aGVsbG9Xb3JsZCE=" } },
                    new Question { Id = "question2", wordItem = new WordItem() {fileName = "audio2.mp3", audioClip = "aGVsbG9Xb3JsZCE=" } },
                    new Question { Id = "question3", wordItem = new WordItem() {fileName = "audio3.mp3", audioClip = "aGVsbG9Xb3JsZCE=" } }
                }
            };
            var updatedTest = new Test
            {
                Id = "testId",
                token = testToken,
                questions = new List<Question>
                {
                    new Question { Id = "question1", wordItem = new WordItem() {fileName = "new_audio1.mp3", audioClip = "aGVsbG9Xb3JsZCE=" } },
                    new Question { Id = "question2", wordItem = new WordItem() {fileName = "new_audio2.mp3", audioClip = "aGVsbG9Xb3JsZCE=" } },
                    new Question { Id = "question3", wordItem = new WordItem() {fileName = "new_audio3.mp3", audioClip = "aGVsbG9Xb3JsZCE=" } },
                    new Question { Id = "question4", wordItem = new WordItem() {fileName = "new_audio4.mp3", audioClip = "aGVsbG9Xb3JsZCE=" } }
                }
            };

            _mockTestRepository.Setup(x => x.UpdateTestQuestion(test));
            _mockTestRepository.Setup(x => x.GetAsyncByToken(testToken, _userId)).ReturnsAsync(updatedTest);

            // Act
            var result = await _testController.UpdateTestFields(test, testToken);

            // Assert
            _mockTestRepository.Verify(x => x.GetAsyncByToken(testToken, _userId), Times.Once);
            var okResult = Assert.IsType<OkObjectResult>(result);
            var resultData = Assert.IsType<TestDetailDto>(okResult.Value);
            Assert.Equal(testToken, resultData?.token);
            Assert.Equal(Resources.Resources.CMSTestPatchSuccessCode, resultData?.status_code);
        }

        [Fact]
        public async Task CloneTest_ValidInput_ReturnsOkResult()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "testToken";
            string testName = "testName";
            string testToken = "newTestToken";
            ConfigFile.ResourcesRootFolder = "testResultsRootFolderPath";
            ConfigFile.TestResultsFolder = "testResultsFolderPath";
            ConfigFile.eQuizAPIBase = "eQuizAPIBasePath";



            var questions = new List<Question> {
                new Question
                {
                    sequenceId= 1,
                    Id="testid",
                promptEn="English Prompt - Selector",
                promptJa="English Prompt - Selector",
                isRequired= true,
                score= 20,
                interfaceTag=InterfaceTags.Selector,
                wordItem=new WordItem{ sequenceId=1, name="calary", fileName="Salary.mp4"}
            } };
            Test test = new Test
            {
                Id = "testId",
                token = token,
                name = "Test",
                questions = questions
            };
            _mockTestRepository.Setup(x => x.GetAsyncByToken(token, _userId)).ReturnsAsync(test);
            _mockTestRepository.Setup(x => x.GetAsyncByToken(testToken, _userId)).ReturnsAsync(null as Test);
            _mockTestRepository.Setup(x => x.UpsertTestAsync(It.IsAny<Test>())).ReturnsAsync(() =>
            {
                _mockTestRepository.Setup(x => x.GetAsyncByToken(testToken, _userId)).ReturnsAsync(test);
                return "newTestId";
            });

            //_mockTestRepository.Setup(x => x.UpsertTestAsync(test)).ReturnsAsync(test.Id);

            _mockAudioFilesRepository.Setup(x => x.GetAsyncByQuestion("testid")).ReturnsAsync(new List<AudioFiles>());

            TestCloneDto testCloneDto = new TestCloneDto
            {
                testName = testName,
                testToken = testToken
            };
            // Act
            var result = await _testController.CloneTest(token, testCloneDto);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnValue = Assert.IsType<TestDetailDto>(okResult.Value);
            Assert.Equal(testToken, returnValue?.token);
            Assert.Equal(Resources.Resources.CMSTestClonePostSuccessCode, returnValue?.status_code);
            _mockTestRepository.Verify(x => x.UpsertTestAsync(It.IsAny<Test>()), Times.Once);
        }

        [Fact]
        public async Task CloneTest_ExistingCloneTest_ReturnsConflictResult()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "testToken";
            string testName = "TestName";
            string testToken = "existingToken";
            ConfigFile.ResourcesRootFolder = "testResultsRootFolderPath";
            ConfigFile.TestResultsFolder = "testResultsFolderPath";
            ConfigFile.eQuizAPIBase = "eQuizAPIBasePath";
            var questions = new List<Question> {
                new Question
                {
                    sequenceId= 1,
                    Id="testid",
                promptEn="English Prompt - Selector",
                promptJa="English Prompt - Selector",
                isRequired= true,
                score= 20,
                interfaceTag=InterfaceTags.Selector,
                wordItem=new WordItem{ sequenceId=1, name="calary", fileName="Salary.mp4"}
            } };
            Test test = new Test
            {
                Id = "testId",
                token = token,
                name = "Test",
                questions = questions
            };

            _mockTestRepository.Setup(x => x.GetAsyncByToken(token, _userId))
                .ReturnsAsync(test);
            _mockTestRepository.Setup(x => x.GetAsyncByToken(testToken))
                .ReturnsAsync(new Test { Id = "existingId", questions = questions });

            _mockTestRepository.Setup(x => x.UpsertTestAsync(test)).ReturnsAsync(test.Id);

            _mockAudioFilesRepository.Setup(x=>x.GetAsyncByQuestion("testid")).ReturnsAsync(new List<AudioFiles>());

            // Act
            TestCloneDto testCloneDto = new TestCloneDto
            {
                testName = testName,
                testToken = testToken
            };
            var result = await _testController.CloneTest(token, testCloneDto);

            // Assert
            var conflictResult = Assert.IsType<ConflictObjectResult>(result);
            var value = conflictResult.Value as TestsDto;
            Assert.Equal(Resources.Resources.CMSTestClonePostConflictCode, value?.status_code);
            Assert.Equal(Resources.Resources.CMSTestClonePostConflictMessage, value?.message);
        }

        [Fact]
        public async Task CloneTest_NullToken_ReturnsBadRequestResult()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            string token = null;
            string testName = "New Test Name";
            string testToken = "new-test-token";

            _mockTestRepository.Setup(x => x.GetAsyncByToken(token, _userId))
                .ReturnsAsync(null as Test);

            // Act
            TestCloneDto testCloneDto = new TestCloneDto
            {
                testName = testName,
                testToken = testToken
            };
            var result = await _testController.CloneTest(token, testCloneDto);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            var content = Assert.IsType<TestDetailDto>(badRequestResult.Value);
            Assert.Equal(token, content?.token);
        }

        [Fact]
        public async Task CloneTest_NullName_ReturnsBadRequestResult()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "existing-test-token";
            string testName = null;
            string testToken = "new-test-token";


            _mockTestRepository.Setup(x => x.GetAsyncByToken(token, _userId))
                .ReturnsAsync(null as Test);

            // Act
            TestCloneDto testCloneDto = new TestCloneDto
            {
                testName = testName,
                testToken = testToken
            };
            var result = await _testController.CloneTest(token, testCloneDto);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            var content = Assert.IsType<TestDetailDto>(badRequestResult.Value);
            Assert.Equal(token, content?.token);
        }

        [Fact]
        public async Task CloneTest_NullTestToken_ReturnsBadRequestResult()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "existing-test-token";
            string testName = "New Test Name";
            string testToken = null;


            _mockTestRepository.Setup(x => x.GetAsyncByToken(token, _userId))
                .ReturnsAsync(null as Test);

            // Act
            TestCloneDto testCloneDto = new TestCloneDto
            {
                testName = testName,
                testToken = testToken
            };
            var result = await _testController.CloneTest(token, testCloneDto);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            var content = Assert.IsType<TestDetailDto>(badRequestResult.Value);
            Assert.Equal(token, content?.token);
        }

        [Fact]
        public async Task CloneTest_NonExistingTest_ReturnsBadRequestResult()
        {
            if (_testController == null)
            {
                InitializeController();
            }

            // Arrange
            string token = "non-existing-test-token";
            string testName = "New Test Name";
            string testToken = "new-test-token";

            _mockTestRepository.Setup(x => x.GetAsyncByToken(token, _userId))
                .ReturnsAsync(null as Test);

            // Act
            TestCloneDto testCloneDto = new TestCloneDto
            {
                testName = testName,
                testToken = testToken
            };
            var result = await _testController.CloneTest(token, testCloneDto);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            var content = Assert.IsType<TestDetailDto>(badRequestResult.Value);
            Assert.NotNull(content?.token);
        }

        [Fact]
        public async Task BatchCloneTest_InvalidToken_ReturnsBadRequestResult()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            var token = "";
            var titleCaption = "Title";
            var yearCaption = "Year";
            var classCaption = "Class";
            var blockCaption = "Block";
            var testTokenPrefix = "new";
            var copiedTestTokenPrefixPoint = 4;

            // Act
            TestBatchCloneDto testBatchCloneDto = new TestBatchCloneDto { titleCaption = titleCaption, yearCaption = yearCaption, classCaption = classCaption, blockCaption = blockCaption, testTokenPrefix = testTokenPrefix, copiedTestTokenPrefixPoint = copiedTestTokenPrefixPoint };
            var result = await _testController.BatchCloneTest(token, testBatchCloneDto);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var dto = Assert.IsType<TestDetailDto>(okResult.Value);
            Assert.Equal(Resources.Resources.CMSTestBatchCloneFailureCode, dto.status_code);
        }

        [Fact]
        public async Task BatchCloneTest_NoMatchingTests_ReturnsOkResult()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            var token = "ss123";
            var titleCaption = "Title";
            var yearCaption = "Year";
            var classCaption = "Class";
            var blockCaption = "Block";
            var testTokenPrefix = "new";
            var copiedTestTokenPrefixPoint = 2;
            var lstTest = new List<Test>();

            _mockTestRepository.Setup(s => s.GetAsyncBatchCloneTests(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(lstTest);

            // Act
            TestBatchCloneDto testBatchCloneDto = new TestBatchCloneDto { titleCaption = titleCaption, yearCaption = yearCaption, classCaption = classCaption, blockCaption = blockCaption, testTokenPrefix = testTokenPrefix, copiedTestTokenPrefixPoint = copiedTestTokenPrefixPoint };
            var result = await _testController.BatchCloneTest(token, testBatchCloneDto);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var dto = Assert.IsType<TestDetailDto>(okResult.Value);
            Assert.Equal(Resources.Resources.CMSTestBatchCloneFailureCode, dto.status_code);
            Assert.Null(dto.token);
            Assert.Equal(0, dto.total ?? 0);
        }

        [Fact]
        public async Task BatchCloneTest_ValidInput_ReturnsOkResult()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "ss1234";
            string titleCaption = "Title";
            string yearCaption = "Year";
            string classCaption = "Class";
            string blockCaption = "Block";
            string testTokenPrefix = "T_";
            int copiedTestTokenPrefixPoint = 2;
            var lstTest = new List<Test>
                {
                    new Test
                    {
                        Id = "1",
                        token = "ss3",
                        name = "Test 1",
                        questions = new List<Question>
                        {
                            new Question { Id = "1", wordItem = new WordItem() {fileName = "audio1.mp3", audioClip = "aGVsbG9Xb3JsZCE=" } },
                            new Question { Id = "2", wordItem = new WordItem() {fileName = "audio2.mp3", audioClip = "aGVsbG9Xb3JsZCE=" } }
                        }
                    },
                    new Test
                    {
                        Id = "2",
                        token = "ss4",
                        name = "Test 2",
                        questions = new List<Question>
                        {
                            new Question { Id = "3", wordItem = new WordItem() {fileName = "audio3.mp3", audioClip = "aGVsbG9Xb3JsZCE=" } },
                            new Question { Id = "4", wordItem = new WordItem() {fileName = "audio4.mp3", audioClip = "aGVsbG9Xb3JsZCE=" } }
                        }
                    }
                };
            _mockTestRepository.Setup(x => x.GetAsyncBatchCloneTests(It.IsAny<string>(), _userId)).ReturnsAsync(lstTest);
            _mockTestRepository.Setup(x => x.UpsertTestAsync(It.IsAny<Test>())).ReturnsAsync("TestId");

            // Act
            TestBatchCloneDto testBatchCloneDto = new TestBatchCloneDto { titleCaption = titleCaption, yearCaption = yearCaption, classCaption = classCaption, blockCaption = blockCaption, testTokenPrefix = testTokenPrefix, copiedTestTokenPrefixPoint = copiedTestTokenPrefixPoint };
            var result = await _testController.BatchCloneTest(token, testBatchCloneDto);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var testDetailDto = Assert.IsType<TestDetailDto>(okResult.Value);
            Assert.Equal(2, testDetailDto.total);
            Assert.Equal($"{testTokenPrefix}3,{testTokenPrefix}4", testDetailDto.token);
            Assert.Equal(Resources.Resources.CMSTestBatchCloneSuccessCode, testDetailDto.status_code);
        }

        [Fact]
        public async Task BatchCloneTest_NoTestsFound_ReturnsOkResult()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            var token = "ss123";
            var titleCaption = "Title";
            var yearCaption = "Year";
            var classCaption = "Class";
            var blockCaption = "Block";
            var testTokenPrefix = "new";
            var copiedTestTokenPrefixPoint = 2;
            _mockTestRepository.Setup(s => s.GetAsyncBatchCloneTests(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync((List<Test>)null);

            // Act
            TestBatchCloneDto testBatchCloneDto = new TestBatchCloneDto { titleCaption = titleCaption, yearCaption = yearCaption, classCaption = classCaption, blockCaption = blockCaption, testTokenPrefix = testTokenPrefix, copiedTestTokenPrefixPoint = copiedTestTokenPrefixPoint };
            var result = await _testController.BatchCloneTest(token, testBatchCloneDto);

            // Assert
            var okObjectResult = Assert.IsType<OkObjectResult>(result);
            var testDetailDto = Assert.IsType<TestDetailDto>(okObjectResult.Value);

            Assert.Null(testDetailDto.token);
            Assert.Equal(0, testDetailDto.total ?? 0);
            Assert.Equal(Resources.Resources.CMSTestBatchCloneFailureCode, testDetailDto.status_code);
        }

        [Fact]
        public async Task DeleteTest_ValidInput_ReturnsOkResult()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "test_token";
            var test = new Test
            {
                token = token,
                questions = new List<Question>()
            };
            _mockTestRepository.Setup(s => s.GetAsyncByToken(token, _userId)).ReturnsAsync(test);
            _mockTestRepository.Setup(s => s.RemoveAsync(token));

            // Act
            var result = await _testController.DeleteTest(token);

            // Assert
            _mockTestRepository.Verify(s => s.GetAsyncByToken(token, _userId), Times.Once);
            _mockTestRepository.Verify(s => s.RemoveAsync(token), Times.Once);
            Assert.IsType<NoContentResult>(result);
        }

        [Fact]
        public async Task DeleteTest_ExceptionThrown_ReturnsInternalServerErrorResult()
        {
            if (_testController == null)
            {
                InitializeController();
            }
            // Arrange
            string token = "test_token";
            var test = new Test
            {
                token = token,
                questions = new List<Question>()
            };
            _mockTestRepository.Setup(s => s.GetAsyncByToken(token, _userId)).ReturnsAsync(test);
            _mockTestRepository.Setup(s => s.RemoveAsync(token)).ThrowsAsync(new Exception());

            // Act
            var result = await _testController.DeleteTest(token);

            // Assert
            _mockTestRepository.Verify(s => s.GetAsyncByToken(token, _userId), Times.Once);
            _mockTestRepository.Verify(s => s.RemoveAsync(token), Times.Once);
            Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, (result as ObjectResult).StatusCode);
        }
    }
}