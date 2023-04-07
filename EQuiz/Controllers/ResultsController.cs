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



                //List<Object> myNewEnumerable = userTest.Cast<Object>().ToList();

                //var flattenedList = CommonFunctions.FlattenList(myNewEnumerable);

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

                //var response = userTest.FirstOrDefault();
                //if (response != null && response?.isFinished == false && response?.additionalDetails?.deadline?.dateTime != null && response?.additionalDetails?.deadline?.dateTime <= DateTime.Now)
                //{
                //    response = EQuiz.StringHelper.CommonFunctions.CalculateFinalScore(response, response);
                //    response.isFinished = true;
                //    var testID = await _testsService.UpsertUserTestAsync(response);
                //}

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
                            participantQuestionScore.incorrectAttempts = ques.attemptedChoices != null ? ques.attemptedChoices.Count : 0;
                        }
                        else if (ques.interfaceTag == InterfaceTags.Doppler)
                        {
                            participantQuestionScore.incorrectAttempts = ques.incorrectTagsDNDPlain != null ? ques.incorrectTagsDNDPlain.Count : 0;
                        }
                        else if (ques.interfaceTag == InterfaceTags.Buckets)
                        {
                            participantQuestionScore.incorrectAttempts = ques.incorrectTagsDNDBucket != null ? ques.incorrectTagsDNDBucket.Count : 0;
                            participantQuestionScore.bucketNumber = ques.incorrectTagsDNDBucket != null ? ques.incorrectTagsDNDBucket.FirstOrDefault().bucketNumber : 0;
                        }
                        else if (ques.interfaceTag == InterfaceTags.Rhymification)
                        {
                            int? incorrectAttemps = 0;
                            foreach (var pairItem in ques.pairs.Where(x => x.isCorrect == false))
                            {
                                incorrectAttemps = pairItem.sequenceId;
                            }
                            participantQuestionScore.incorrectAttempts = incorrectAttemps;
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
                //td.Cell(rowNo, 1).SetValue("Name");
                //td.Cell(rowNo, 2).SetValue("Token");
                //td.Cell(rowNo, 3).SetValue("Finished On");
                //td.Cell(rowNo, 4).SetValue("Last Modified On");
                //td.Cell(rowNo, 5).SetValue("Randomize Questions?");
                //td.Cell(rowNo, 6).SetValue("Randomize Choices?");
                //td.Cell(rowNo, 7).SetValue("Replay Sound Limit");
                //td.Cell(rowNo, 8).SetValue("Is Unlimited Replay?");
                //td.Cell(rowNo, 9).SetValue("Deadline");
                //td.Cell(rowNo, 10).SetValue("Deadline Enabled?");
                //td.Cell(rowNo, 11).SetValue("Timer Minutes");
                //td.Cell(rowNo, 12).SetValue("Time Seconds");

                if(lstTestResult!=null && lstTestResult.Count > 0)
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
                        //td.Cell(rowNo, 1).SetValue(test.name);
                        //td.Cell(rowNo, 2).SetValue(test.token);
                        //td.Cell(rowNo, 3).SetValue(test.finishedOn.ToString("o"));
                        //td.Cell(rowNo, 4).SetValue(test.lastModifiedDate.ToString("o"));
                        //td.Cell(rowNo, 5).SetValue(test.additionalDetails.isRandomizeQuestions);
                        //td.Cell(rowNo, 6).SetValue(test.additionalDetails.isRandomizeChoices);
                        //td.Cell(rowNo, 7).SetValue(test.additionalDetails.replaySoundLimit);
                        //td.Cell(rowNo, 8).SetValue(test.additionalDetails.isUnlimitedReplay);
                        //td.Cell(rowNo, 9).SetValue(test.additionalDetails.deadline.dateTime.ToString("o"));
                        //td.Cell(rowNo, 10).SetValue(test.additionalDetails.deadline.isEnabled);
                        //td.Cell(rowNo, 11).SetValue(test.additionalDetails.timer.minutes);
                        //td.Cell(rowNo, 12).SetValue(test.additionalDetails.timer.seconds);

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

                    //rowNo = rowNo + 1;
                    //td.Cell(rowNo, 1).SetValue("Question Title");
                    //td.Cell(rowNo, 2).SetValue("Sequence No");

                    //td.Row(rowNo).Style.Font.Bold = true;

                    //rowNo = rowNo + 1;
                    //foreach (var item in questionTitlesGroup)
                    //{
                    //    td.Cell(rowNo, 1).SetValue(item.QuestionTitle);
                    //    td.Cell(rowNo, 2).SetValue(item.SequenceId);
                    //    rowNo = rowNo + 1;
                    //}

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
                            ws.Cell(1, 3).SetValue("Incorrect Attempts");

                            x = 2;
                            foreach (var ques in participantQuestionScores.Where(x => x.SequenceId == item.SequenceId))
                            {
                                ws.Cell(x, 1).SetValue(ques.StudentId);
                                ws.Cell(x, 2).SetValue(ques.gainScore);
                                ws.Cell(x, 3).SetValue(ques.incorrectAttempts);
                                x = x + 1;
                            }
                        }
                        else if (item.interfaceTag == InterfaceTags.Buckets)
                        {
                            ws.Cell(1, 1).SetValue("Student Id");
                            ws.Cell(1, 2).SetValue("Gained Score");
                            ws.Cell(1, 3).SetValue("Incorrect Attempts");
                            ws.Cell(1, 4).SetValue("Bucket Number");

                            x = 2;
                            foreach (var ques in participantQuestionScores.Where(x => x.SequenceId == item.SequenceId))
                            {
                                ws.Cell(x, 1).SetValue(ques.StudentId);
                                ws.Cell(x, 2).SetValue(ques.gainScore);
                                ws.Cell(x, 3).SetValue(ques.incorrectAttempts);
                                ws.Cell(x, 4).SetValue(ques.bucketNumber);
                                x = x + 1;
                            }
                        }
                        else if (item.interfaceTag == InterfaceTags.Rhymification)
                        {
                            ws.Cell(1, 1).SetValue("Student Id");
                            ws.Cell(1, 2).SetValue("Gained Score");
                            ws.Cell(1, 3).SetValue("Total Achieveable Score");
                            ws.Cell(1, 4).SetValue("Incorrect Attempts");

                            x = 2;
                            foreach (var ques in participantQuestionScores.Where(x => x.SequenceId == item.SequenceId))
                            {
                                ws.Cell(x, 1).SetValue(ques.StudentId);
                                ws.Cell(x, 2).SetValue(ques.gainScore);
                                ws.Cell(x, 3).SetValue(ques.score);
                                ws.Cell(x, 4).SetValue(ques.incorrectAttempts);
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
