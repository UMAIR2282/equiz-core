using ClosedXML.Excel;
using EQuiz.BAL.Services;
using EQuiz.BAL.Utils;
using EQuiz.DAL.Models;
using EQuiz.Objects;
using EQuiz.StringHelper;
using EQuiz.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Newtonsoft.Json;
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
        //[Authorize(Roles = "Participant,Tester")]
        public async Task<IActionResult> CMSVisualization(string token="se335")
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
                        questions = response?.Questions,
                    },
                    status_code = Resources.Resources.CMSVisualizationGetSuccessCode,
                    serverDateTime = DateTime.UtcNow
                });
            }

            if ((response?.Submission?.completed ?? 0) > 0 && (response?.Submission?.inProgress ?? 0) > 0)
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
            if ((response?.Submission?.completed ?? 0) == 0 && (response?.Submission?.inProgress ?? 0) == 0)
            {
                return Ok(new UserTestDataResponseDto
                {
                    data = new UserTestDataDto
                    {
                        token = token,
                        name = response?.TestName ?? string.Empty,
                        totalNumOfQuestions = response?.Questions.ToList().Count,
                    },
                    status_code = Resources.Resources.CMSVisualizationGetNoResponseSuccessCode,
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
        //[Authorize(Roles = "Administrator,Teacher")]
        public async Task<IActionResult> GetTestResult(string token = "se335")
        {
            try
            {
                var userTest = await _testsService.GetAsyncAllByToken(token);

                foreach (var item in userTest)
                {
                    if (item != null && item?.isFinished == false && item?.additionalDetails?.deadline?.dateTime != null && item?.additionalDetails?.deadline?.dateTime <= DateTime.Now)
                    {
                        item.questions = CommonFunctions.QuestionsForceSubmission(item.questions);
                        var testItem = CommonFunctions.CalculateFinalScore(item, item);
                        testItem.isFinished = true;
                        await _testsService.UpsertUserTestAsync(testItem);
                    }
                }

                var lstTestResult = await _testsService.GetAsyncTestResult(token);

                if (lstTestResult == null || lstTestResult?.Count <= 0)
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
                        //participantQuestionScore.Attempts = ques.totalNoOfAttempts;

                        if (ques.interfaceTag == InterfaceTags.Gamification)
                        {
                            foreach (var choice in ques.attemptedChoices)
                            {
                                participantQuestionScore.incorrectAttempts.Add(choice.item);
                            }
                        }
                        else if (ques.interfaceTag == InterfaceTags.Doppler)
                        {
                            foreach (var incorrectTagsDNDPlain in ques.incorrectTagsDNDPlain)
                            {
                                var targetItem = ques.targetItems.Where(x => x.sequenceId == incorrectTagsDNDPlain.randomizedSequenceId).FirstOrDefault();
                                var name = targetItem != null && !string.IsNullOrWhiteSpace(targetItem.name) ? targetItem.name : "";
                                participantQuestionScore.incorrectAttempts.Add(name);
                            }
                        }
                        else if (ques.interfaceTag == InterfaceTags.Buckets)
                        {
                            participantQuestionScore.incorrectTagsDNDBuckets = ques.incorrectTagsDNDBucket;
                            participantQuestionScore.firstHeaderItems = ques.firstHeaderItems;
                            participantQuestionScore.secondHeaderItems = ques.secondHeaderItems;
                            participantQuestionScore.thirdHeaderItems = ques.thirdHeaderItems;
                            participantQuestionScore.fourthHeaderItems = ques.fourthHeaderItems;
                        }
                        else if (ques.interfaceTag == InterfaceTags.Rhymification)
                        {
                            foreach (var pairItem in ques.pairs.Where(x => x.isCorrect == false))
                            {
                                participantQuestionScore.incorrectAttempts.Add(pairItem.firstName + "/" + pairItem.secondName + ":" + pairItem.givenAnswered.ToString());
                            }
                        }

                        participantQuestionScore.score = ques.gainScore;
                        participantQuestionScore.SequenceId = ques.sequenceId;
                        participantQuestionScore.QuestionTitle = ques.promptEn;
                        participantQuestionScore.interfaceTag = ques.interfaceTag;
                        participantQuestionScores.Add(participantQuestionScore);
                    }
                }

                List<ParticipantQuestionScore> questionsGroup = participantQuestionScores.GroupBy(t => new { SequenceId = t.SequenceId }, (key, g) => g.OrderByDescending(y => y.SequenceId).First()).OrderBy(x => x.SequenceId).ToList();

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

                int rowNo = 1;

                if (lstTestResult != null && lstTestResult.Count > 0)
                {
                    var testJson = JsonConvert.SerializeObject(lstTestResult.FirstOrDefault());

                    var flattenTestJson = JsonHelper.DeserializeAndFlatten(testJson);

                    if (flattenTestJson != null && flattenTestJson.Count > 0)
                    {
                        int colNo = 1;
                        foreach (var flattenElem in flattenTestJson)
                        {
                            if (flattenElem.Key != null)
                            {
                                td.Cell(rowNo, colNo).SetValue(flattenElem.Key.ToString());
                            }
                            colNo++;
                        }
                    }

                    rowNo = rowNo + 1;
                    foreach (var item in lstTestResult)
                    {

                        var json = JsonConvert.SerializeObject(item);

                        var flattenJson = JsonHelper.DeserializeAndFlatten(json);

                        if (flattenJson != null && flattenJson.Count > 0)
                        {
                            int colNo = 1;
                            foreach (var flattenElem in flattenJson)
                            {
                                if (flattenElem.Value != null)
                                {
                                    td.Cell(rowNo, colNo).SetValue(flattenElem.Value.ToString());
                                }
                                colNo++;
                            }
                        }

                        rowNo = rowNo + 1;
                    }

                    td.Columns().AdjustToContents();
                    td.Row(1).Style.Font.Bold = true;


                    foreach (var item in questionsGroup)
                    {
                        string WorksheetTitle = "Results-" + item.SequenceId;


                        workbook.AddWorksheet(WorksheetTitle);
                        var ws = workbook.Worksheet(WorksheetTitle);

                        Dictionary<List<int>, string> result = new Dictionary<List<int>, string>();
                        int x = 1;
                        if (item.interfaceTag == InterfaceTags.Selector)
                        {
                            ws.Cell(1, 1).SetValue("Student Id");
                            ws.Cell(1, 2).SetValue("Gained Score");

                            x = 2;
                            foreach (var ques in participantQuestionScores.Where(x => x.SequenceId == item.SequenceId))
                            {
                                ws.Cell(x, 1).SetValue(ques.StudentId);
                                ws.Cell(x, 2).SetValue(ques.gainScore);
                                x = x + 1;
                            }
                        }
                        else if (item.interfaceTag == InterfaceTags.Gamification || item.interfaceTag == InterfaceTags.Doppler)
                        {
                            ws.Cell(1, 1).SetValue("Student Id");
                            ws.Cell(1, 2).SetValue("Gained Score");

                            x = 2;
                            foreach (var ques in participantQuestionScores.Where(x => x.SequenceId == item.SequenceId))
                            {
                                ws.Cell(x, 1).SetValue(ques.StudentId);
                                ws.Cell(x, 2).SetValue(ques.gainScore);

                                var colNo = 3;
                                int attemptNo = 1;
                                foreach (var incorrect in ques.incorrectAttempts)
                                {
                                    ws.Cell(1, colNo).SetValue("Incorrect Attempt " + attemptNo);
                                    ws.Cell(x, colNo).SetValue(incorrect);
                                    colNo = colNo + 1;
                                    attemptNo = attemptNo + 1;
                                }
                                x = x + 1;
                            }
                        }
                        else if (item.interfaceTag == InterfaceTags.Buckets)
                        {
                            ws.Cell(1, 1).SetValue("Student Id");
                            ws.Cell(1, 2).SetValue("Gained Score");
                            ws.Cell(1, 3).SetValue("Incorrect Attempts");


                            x = 2;
                            foreach (var ques in participantQuestionScores.Where(x => x.SequenceId == item.SequenceId))
                            {
                                ws.Cell(x, 1).SetValue(ques.StudentId);
                                ws.Cell(x, 2).SetValue(ques.gainScore);

                                List<string> lstIncorrectTags = new List<string>();
                                foreach (var tag in ques.incorrectTagsDNDBuckets)
                                {
                                    var bucketNo = tag.bucketNumber;
                                    var randomizedSequenceId = tag.randomizedSequenceId;

                                    if (bucketNo == 1)
                                    {
                                        var headerItem = ques.firstHeaderItems.Where(x => x.sequenceId == randomizedSequenceId).FirstOrDefault();
                                        if (headerItem != null)
                                        {
                                            lstIncorrectTags.Add(headerItem.name + "(first)");
                                        }
                                    }
                                    else if (bucketNo == 2)
                                    {
                                        var headerItem = ques.secondHeaderItems.Where(x => x.sequenceId == randomizedSequenceId).FirstOrDefault();
                                        if (headerItem != null)
                                        {
                                            lstIncorrectTags.Add(headerItem.name + "(second)");
                                        }
                                    }
                                    else if (bucketNo == 3)
                                    {
                                        var headerItem = ques.thirdHeaderItems.Where(x => x.sequenceId == randomizedSequenceId).FirstOrDefault();
                                        if (headerItem != null)
                                        {
                                            lstIncorrectTags.Add(headerItem.name + "(third)");
                                        }
                                    }
                                    else if (bucketNo == 4)
                                    {
                                        var headerItem = ques.fourthHeaderItems.Where(x => x.sequenceId == randomizedSequenceId).FirstOrDefault();
                                        if (headerItem != null)
                                        {
                                            lstIncorrectTags.Add(headerItem.name + "(fourth)");
                                        }
                                    }
                                }

                                string incorrectTags = string.Join(",", lstIncorrectTags);
                                ws.Cell(x, 3).SetValue(incorrectTags);

                                x = x + 1;
                            }
                        }
                        else if (item.interfaceTag == InterfaceTags.Rhymification)
                        {
                            ws.Cell(1, 1).SetValue("Student Id");
                            ws.Cell(1, 2).SetValue("Gained Score");
                            ws.Cell(1, 3).SetValue("Total Achieveable Score");

                            x = 2;
                            foreach (var ques in participantQuestionScores.Where(x => x.SequenceId == item.SequenceId))
                            {
                                ws.Cell(x, 1).SetValue(ques.StudentId);
                                ws.Cell(x, 2).SetValue(ques.gainScore);
                                ws.Cell(x, 3).SetValue(ques.score);
                                var colNo = 4;
                                int attemptNo = 1;
                                foreach (var incorrect in ques.incorrectAttempts)
                                {
                                    ws.Cell(1, colNo).SetValue("Incorrect Attempt " + attemptNo);
                                    ws.Cell(x, colNo).SetValue(incorrect);
                                    colNo = colNo + 1;
                                    attemptNo = attemptNo + 1;
                                }
                                x = x + 1;
                            }
                        }
                        ws.Columns().AdjustToContents();
                        ws.Row(1).Style.Font.Bold = true;

                    }
                    workbook.SaveAs(filePath);
                }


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
