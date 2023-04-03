using ClosedXML.Excel;
using EQuiz.BAL.Services;
using EQuiz.BAL.Utils;
using EQuiz.Objects;
using EQuiz.StringHelper;
using EQuiz.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using System.Data;
using System.Security.Claims;

namespace EQuiz.Controllers
{
    [Route("api")]
    [ApiController]
    public class ResultsController : ControllerBase
    {
        private readonly TestsService _testsService;
        private readonly ILogger<ParticipantController> _logger;
        [Obsolete]
        private Microsoft.AspNetCore.Hosting.IHostingEnvironment _hostingEnvironment;
        private string projectRootFolder;

        private readonly AudioFilesProcessor _audioFileProcessor;

        [Obsolete]
        public ResultsController(TestsService testsService, ILogger<ParticipantController> logger, Microsoft.AspNetCore.Hosting.IHostingEnvironment hostingEnvironment, AudioFilesProcessor audioFileProcessor)
        {
            _testsService = testsService;
            _logger = logger;
            _hostingEnvironment = hostingEnvironment;
            projectRootFolder = hostingEnvironment.ContentRootPath;
            _audioFileProcessor = audioFileProcessor;

        }

        #region Results

        [HttpGet]
        [Route("cms/visualization/{token}")]
        [Authorize(Roles = "Participant,Tester")]
        public async Task<IActionResult> CMSVisualization(string token)
        {
            var response = await ResultsService.GetVisualizationResults(_testsService, token);

            if ((response?.Submission?.completed ?? 0) == 0 && (response?.Submission?.inProgress ?? 0) > 0)
            {
                return Ok(new UserTestDataResponseDto
                {
                    data = new UserTestDataDto
                    {
                        token = token,
                        name = response?.TestName ?? string.Empty,
                        submission = response?.Submission,
                    },
                    status_code = Resources.Resources.CMSVisualizationGetSuccessCode,
                    serverDateTime = DateTime.UtcNow
                });
            }

            if ((response?.Submission?.inProgress ?? 0) > 0 && (response?.Submission?.inProgress ?? 0) > 0)
            {
                return Ok(new UserTestDataResponseDto
                {
                    data = new UserTestDataDto
                    {
                        token = token,
                        name = response?.TestName ?? string.Empty,
                        submission = response?.Submission,
                        overallPerformance = response?.OverallPerformance,
                        questions = response?.Questions,

                    },
                    message = "",
                    status_code = Resources.Resources.CMSVisualizationGetSuccessCode,
                    serverDateTime = DateTime.UtcNow
                });
            }

            return Ok(new UserTestDataResponseDto
            {
                data = new UserTestDataDto
                {
                    submission = response?.Submission,
                },
                status_code = Resources.Resources.CMSVisualizationGetSuccessCode,
                serverDateTime = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("cms/test/result/{token}")]
        [Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> GetTestResult(string token)
        {
            try
            {
                var userTest = await _testsService.GetAsyncAllByToken(token);
                var response = userTest.FirstOrDefault();
                if (response != null && response?.isFinished == false && response?.additionalDetails?.deadline?.dateTime != null && response?.additionalDetails?.deadline?.dateTime <= DateTime.Now)
                {
                    response = EQuiz.StringHelper.CommonFunctions.CalculateFinalScore(response, response);
                    response.isFinished = true;
                    var testID = await _testsService.UpsertUserTestAsync(response);
                }

                var lstTestResult = await _testsService.GetAsyncTestResult(token);

                if(lstTestResult?.Count <= 0)
                {
                    return NotFound(new UserTestDetailDto
                    {
                        message = Resources.Resources.CMSTestResultGetNotFoundMessage,
                        status_code = Resources.Resources.CMSTestResultGetFailureCode
                    });
                }

                var test = lstTestResult.GroupBy(t => new { token = t.token }, (key, g) => g.OrderByDescending(y => y.token).First()).OrderBy(x => x.token).FirstOrDefault();

                List<ParticipantQuestionScore> participantQuestionScores = new List<ParticipantQuestionScore>();

                foreach (var item in lstTestResult)
                {
                    var prticipant = item.Participant;

                    var testQuestions = item.questions;
                    foreach (var ques in testQuestions)
                    {
                        ParticipantQuestionScore participantQuestionScore = new ParticipantQuestionScore();
                        participantQuestionScore.StudentId = prticipant != null && prticipant.Count > 0 ? prticipant.FirstOrDefault().Identifier : "";
                        participantQuestionScore.score = ques.score;
                        participantQuestionScore.gainScore = ques.gainScore;
                        participantQuestionScore.Attempts = ques.totalNoOfAttempts;
                        participantQuestionScore.score = ques.gainScore;
                        participantQuestionScore.SequenceId = ques.sequenceId;
                        participantQuestionScore.QuestionTitle = ques.promptEn;
                        participantQuestionScores.Add(participantQuestionScore);
                    }
                }

                var questionsGroup = participantQuestionScores.GroupBy(t => new { SequenceId = t.SequenceId }, (key, g) => g.OrderByDescending(y => y.SequenceId).First()).OrderBy(x => x.SequenceId).ToList();

                var questionTitlesGroup = participantQuestionScores.GroupBy(t => new { SequenceId = t.SequenceId, QuestionTitle = t.QuestionTitle }, (key, g) => g.OrderByDescending(y => y.SequenceId).First()).OrderBy(x => x.SequenceId).ToList();

                string folderPath = Path.Combine(projectRootFolder.ToString(), ConfigFile.TestResultsFolder);
                string fileName = "results-" + token + "-" + DateTime.UtcNow.ToString("o").Replace(".", "-").Replace(":", "-") + ".xlsx";
                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);
                var filePath = $"{folderPath}\\" + fileName + "";

                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }

                var workbook = new XLWorkbook();

                string WorksheetTestDetails = "Test Details";


                workbook.AddWorksheet(WorksheetTestDetails);
                var td = workbook.Worksheet(WorksheetTestDetails);


                td.Cell(1, 1).SetValue("Name");
                td.Cell(1, 2).SetValue("Token");
                td.Cell(1, 3).SetValue("Finished On");


                td.Cell(2, 1).SetValue(test.name);
                td.Cell(2, 2).SetValue(test.token);
                td.Cell(2, 3).SetValue(test.finishedOn.ToString("o"));

                td.Cell(4, 1).SetValue("Question Title");
                td.Cell(4, 2).SetValue("Sequence No");

                int xx = 5;
                foreach (var item in questionTitlesGroup)
                {
                    td.Cell(xx, 1).SetValue(item.QuestionTitle);
                    td.Cell(xx, 2).SetValue(item.SequenceId);
                    xx = xx + 1;
                }

                td.Columns().AdjustToContents();
                td.Row(1).Style.Font.Bold = true;
                td.Row(4).Style.Font.Bold = true;

                foreach (var item in questionsGroup)
                {
                    string WorksheetTitle = "Results-" + item.SequenceId;


                    workbook.AddWorksheet(WorksheetTitle);
                    var ws = workbook.Worksheet(WorksheetTitle);

                    Dictionary<List<int>, string> result = new Dictionary<List<int>, string>();
                    int x = 1;
                    int y = 1;

                    ws.Cell(1, 1).SetValue("Student Id");
                    ws.Cell(1, 2).SetValue("Attempts");
                    ws.Cell(1, 3).SetValue("Score");

                    x = 2;
                    y = 1;
                    foreach (var ques in participantQuestionScores.Where(x => x.SequenceId == item.SequenceId))
                    {
                        ws.Cell(x, 1).SetValue(ques.StudentId);
                        ws.Cell(x, 2).SetValue(ques.Attempts);
                        ws.Cell(x, 3).SetValue(ques.gainScore);
                        x = x + 1;
                    }
                    
                    /*
                    foreach (var ques in participantQuestionScores.Where(x => x.SequenceId == item.SequenceId))
                    {
                        ws.Cell(x, y).SetValue("Student Id");
                        y = y + 1;
                        ws.Cell(x, y).SetValue("Attempts");
                        y = y + 1;
                        ws.Cell(x, y).SetValue("Score");
                        y = y + 1;
                    }
                    x = 2;
                    y = 1;
                    foreach (var ques in participantQuestionScores.Where(x => x.SequenceId == item.SequenceId))
                    {
                        ws.Cell(x, y).SetValue(ques.StudentId);
                        y = y + 1;
                        ws.Cell(x, y).SetValue(ques.Attempts);
                        y = y + 1;
                        ws.Cell(x, y).SetValue(ques.score);
                        y = y + 1;
                    }
                    */
                    ws.Columns().AdjustToContents();
                    ws.Row(1).Style.Font.Bold = true;

                }
                workbook.SaveAs(filePath);

                return Ok(new UserTestDetailDto
                {
                    resultFile = ConfigFile.eQuizAPIBase + "/" + ConfigFile.TestResultsFolder + "/" + fileName,
                    status_code = Resources.Resources.CMSTestResultGetSuccessCode
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        #endregion
    }
}
