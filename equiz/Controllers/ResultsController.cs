using ClosedXML.Excel;
using DocumentFormat.OpenXml.Office2013.Word;
using EQuiz.BAL.Services;
using EQuiz.BAL.Utils;
using EQuiz.DAL.Models;
using EQuiz.Objects;
using EQuiz.StringHelper;
using EQuiz.Utility;
using Irony.Parsing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Data;
using System.Security.Claims;
using System.Xml.Schema;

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
        [Authorize(Roles = "Tester,Administrator,Teacher")]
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


            if ((response?.Submission?.completed ?? 0) > 0)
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
                UserTestDataResponseDto result = new UserTestDataResponseDto
                {
                    data = new UserTestDataDto
                    {
                        token = token,
                        name = response?.TestName ?? string.Empty,
                        totalNumOfQuestions = response?.Questions?.ToList().Count,
                    },
                    status_code = Resources.Resources.CMSVisualizationGetNoResponseSuccessCode,
                    serverDateTime = DateTime.UtcNow
                };
                return Ok(result);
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
        [Authorize(Roles = "Tester,Administrator,Teacher")]
        public async Task<IActionResult> GetTestResult(string token)
        {
            try
            {
                var userTest = await _testsService.GetAsyncAllByToken(token);

                foreach (var item in userTest)
                {
                    if (item != null && item?.isFinished == false && item?.additionalDetails?.deadline?.dateTime != null && item?.additionalDetails?.deadline?.dateTime <= DateTime.Now)
                    {
                        item.questions = CommonFunctions.QuestionsForceSubmission(item.questions);
                        var testItem = CommonFunctions.CalculateFinalScore(item);
                        testItem.isFinished = true;
                        testItem.finishedOn = DateTime.UtcNow;
                        await _testsService.UpsertUserTestAsync(testItem);
                    }
                }

                var lstTestResult = await _testsService.GetAsyncTestResult(token);

                if (lstTestResult == null || lstTestResult?.Count <= 0)
                {
                    Test testDetails = await _testsService.GetAsyncByToken(token);
                    if (testDetails != null)
                    {
                        string fileName = GenerateTestExcel(token, testDetails);
                        return Ok(new UserTestDetailDto
                        {
                            resultFile = Path.Combine(ConfigFile.eQuizAPIBase, ConfigFile.ResourcesRootFolder, ConfigFile.TestResultsFolder, fileName),
                            status_code = Resources.Resources.CMSTestResultGetSuccessCode
                        });
                    }
                    else
                    {
                        return NotFound(new UserTestDetailDto
                        {
                            message = Resources.Resources.CMSTestResultGetNotFoundMessage,
                            status_code = Resources.Resources.CMSTestResultGetFailureCode
                        });
                    }

                }
                else
                {
                    string fileName = GenerateUserResponseExcel(token, lstTestResult);
                    return Ok(new UserTestDetailDto
                    {
                        resultFile = Path.Combine(ConfigFile.eQuizAPIBase, ConfigFile.ResourcesRootFolder, ConfigFile.TestResultsFolder, fileName),
                        status_code = Resources.Resources.CMSTestResultGetSuccessCode
                    });
                }



            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        private string GenerateTestExcel(string token, Test testDetails)
        {
            string folderPath = Path.Combine(projectRootFolder.ToString(), ConfigFile.ResourcesRootFolder, ConfigFile.TestResultsFolder);
            string fileName = "results-" + token + "-" + DateTime.UtcNow.ToString("o").Replace(".", "-").Replace(":", "-") + ".xlsx";
            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);
            var filePath = $"{folderPath}/" + fileName + "";

            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }

            var workbook = new XLWorkbook();

            string WorksheetTestDetails = "Test Details";


            workbook.AddWorksheet(WorksheetTestDetails);
            var td = workbook.Worksheet(WorksheetTestDetails);

            int collNo = 1;
            int rowNo = 1;
            if (testDetails != null)
            {
                var resultTest = testDetails;
                td.Cell(rowNo, 1).SetValue("Token");
                td.Cell(rowNo, 2).SetValue(resultTest.token);
                rowNo++;

                td.Cell(rowNo, 1).SetValue("Name");
                td.Cell(rowNo, 2).SetValue(resultTest.name);
                rowNo = rowNo + 2;

                td.Cell(rowNo, 1).SetValue("Additional Details:");
                rowNo++;

                td.Cell(rowNo, 1).SetValue("Timer");
                td.Cell(rowNo, 2).SetValue(resultTest.additionalDetails.timer != null ? (resultTest.additionalDetails.timer.isEnabled ? "Enabled" : "Disabled") : "Disabled");
                rowNo++;
                if (resultTest.additionalDetails.timer != null && resultTest.additionalDetails.timer.isEnabled)
                {
                    td.Cell(rowNo, 1).SetValue("Timer Minutes");
                    td.Cell(rowNo, 2).SetValue(resultTest.additionalDetails.timer.minutes);
                    rowNo++;

                    td.Cell(rowNo, 1).SetValue("Timer Seconds");
                    td.Cell(rowNo, 2).SetValue(resultTest.additionalDetails.timer.seconds);
                    rowNo++;
                }

                td.Cell(rowNo, 1).SetValue("Dead Line");
                td.Cell(rowNo, 2).SetValue(resultTest.additionalDetails.deadline != null ? (resultTest.additionalDetails.deadline.isEnabled ? "Enabled" : "Disabled") : "Disabled");
                rowNo++;

                if (resultTest.additionalDetails.deadline != null && resultTest.additionalDetails.deadline.isEnabled && resultTest.additionalDetails.deadline.dateTime != null)
                {
                    td.Cell(rowNo, 1).SetValue("Dead Line Date Time");
                    td.Cell(rowNo, 2).SetValue(resultTest.additionalDetails.deadline.dateTime.Value.ToString("o"));
                    rowNo++;
                }

                td.Cell(rowNo, 1).SetValue("Randomize Questions");
                td.Cell(rowNo, 2).SetValue(resultTest.additionalDetails.isRandomizeQuestions ? "True" : "False");
                rowNo++;

                td.Cell(rowNo, 1).SetValue("Randomize Choices");
                td.Cell(rowNo, 2).SetValue(resultTest.additionalDetails.isRandomizeChoices ? "True" : "False");
                rowNo++;

                td.Cell(rowNo, 1).SetValue("Reply Sound Limit");
                td.Cell(rowNo, 2).SetValue(resultTest.additionalDetails.replaySoundLimit);
                rowNo++;

                td.Cell(rowNo, 1).SetValue("Unlimited Reply");
                td.Cell(rowNo, 2).SetValue(resultTest.additionalDetails.isUnlimitedReplay ? "True" : "False");
                rowNo = rowNo + 2;

                td.Cell(rowNo, 1).SetValue("Questions");
                rowNo = rowNo + 2;

                foreach (var item in resultTest.questions)
                {
                    td.Cell(rowNo, 1).SetValue("promptEn");
                    td.Cell(rowNo, 2).SetValue(item.promptEn);
                    rowNo++;

                    td.Cell(rowNo, 1).SetValue("promptJa");
                    td.Cell(rowNo, 2).SetValue(item.promptJa);
                    rowNo++;

                    td.Cell(rowNo, 1).SetValue("Score");
                    td.Cell(rowNo, 2).SetValue(item.score);
                    rowNo++;

                    td.Cell(rowNo, 1).SetValue("Interface");
                    td.Cell(rowNo, 2).SetValue(item.interfaceTag.ToString());
                    rowNo++;

                    if (item.interfaceTag == InterfaceTags.Selector)
                    {
                        td.Cell(rowNo, 1).SetValue("Name:");
                        td.Cell(rowNo, 2).SetValue(item.wordItem != null ? item.wordItem.name.ToString() : "");
                        rowNo = rowNo + 2;
                    }
                    else if (item.interfaceTag == InterfaceTags.Gamification)
                    {
                        td.Cell(rowNo, 1).SetValue("Name:");
                        td.Cell(rowNo, 2).SetValue(item.wordItems != null ? item.wordItems.name.ToString() : "");
                        rowNo = rowNo + 2;
                    }
                    else if (item.interfaceTag == InterfaceTags.Rhymification)
                    {
                        if (item.pairs != null && item.pairs.Count > 0)
                        {

                            int i = 1;
                            foreach (var pair in item.pairs)
                            {
                                string number = Helper.NumberToWords(i);
                                td.Cell(rowNo, 1).SetValue(number + " Pair:");
                                rowNo++;
                                td.Cell(rowNo, 1).SetValue("First Name");
                                td.Cell(rowNo, 2).SetValue(pair.firstName);
                                rowNo++;

                                td.Cell(rowNo, 1).SetValue("Second Name");
                                td.Cell(rowNo, 2).SetValue(pair.secondName);
                                rowNo++;

                                td.Cell(rowNo, 1).SetValue("Rhymed");
                                td.Cell(rowNo, 2).SetValue(pair.isRhymed != null && Convert.ToBoolean(pair.isRhymed) ? "True" : "False");
                                rowNo++;
                                i++;
                            }
                        }
                        rowNo++;
                    }
                    else if (item.interfaceTag == InterfaceTags.Doppler)
                    {
                        td.Cell(rowNo, 1).SetValue("Source Item Name");
                        td.Cell(rowNo, 2).SetValue(item.sourceItem.name);
                        rowNo++;
                        if (item.targetItems != null && item.targetItems.Count > 0)
                        {
                            int i = 1;
                            foreach (var target in item.targetItems)
                            {
                                string number = Helper.NumberToWords(i);
                                td.Cell(rowNo, 1).SetValue(number + " Target Item:");
                                rowNo++;
                                td.Cell(rowNo, 1).SetValue("Name");
                                td.Cell(rowNo, 2).SetValue(target.name);
                                rowNo++;
                                i++;
                            }
                        }

                        rowNo++;
                    }
                    else if (item.interfaceTag == InterfaceTags.Buckets)
                    {
                        td.Cell(rowNo, 1).SetValue("First Header Name");
                        td.Cell(rowNo, 2).SetValue(item.firstHeader != null ? item.firstHeader.name : "");
                        rowNo++;

                        td.Cell(rowNo, 1).SetValue("Second Header Name");
                        td.Cell(rowNo, 2).SetValue(item.secondHeader != null ? item.secondHeader.name : "");
                        rowNo++;

                        td.Cell(rowNo, 1).SetValue("Third Header Name");
                        td.Cell(rowNo, 2).SetValue(item.thirdHeader != null ? item.thirdHeader.name : "");
                        rowNo++;

                        td.Cell(rowNo, 1).SetValue("Fourth Header Name");
                        td.Cell(rowNo, 2).SetValue(item.fourthHeader != null ? item.fourthHeader.name : "");
                        rowNo++;

                        if (item.firstHeaderItems != null && item.firstHeaderItems.Count > 0)
                        {
                            int i = 1;
                            foreach (var header in item.firstHeaderItems)
                            {
                                string number = Helper.NumberToWords(i);
                                td.Cell(rowNo, 1).SetValue("First Header Item:");
                                rowNo++;
                                td.Cell(rowNo, 1).SetValue("Name");
                                td.Cell(rowNo, 2).SetValue(header.name);
                                rowNo++;
                                i++;
                            }
                        }
                        if (item.secondHeaderItems != null && item.secondHeaderItems.Count > 0)
                        {
                            int i = 1;
                            foreach (var header in item.secondHeaderItems)
                            {
                                string number = Helper.NumberToWords(i);
                                td.Cell(rowNo, 1).SetValue("Second Header Item:");
                                rowNo++;
                                td.Cell(rowNo, 1).SetValue("Name");
                                td.Cell(rowNo, 2).SetValue(header.name);
                                rowNo++;
                                i++;
                            }
                        }
                        if (item.thirdHeaderItems != null && item.thirdHeaderItems.Count > 0)
                        {
                            int i = 1;
                            foreach (var header in item.thirdHeaderItems)
                            {
                                string number = Helper.NumberToWords(i);
                                td.Cell(rowNo, 1).SetValue("Third Header Item:");
                                rowNo++;
                                td.Cell(rowNo, 1).SetValue("Name");
                                td.Cell(rowNo, 2).SetValue(header.name);
                                rowNo++;
                                i++;
                            }
                        }
                        if (item.fourthHeaderItems != null && item.fourthHeaderItems.Count > 0)
                        {
                            int i = 1;
                            foreach (var header in item.fourthHeaderItems)
                            {
                                string number = Helper.NumberToWords(i);
                                td.Cell(rowNo, 1).SetValue("Fourth Header Item:");
                                rowNo++;
                                td.Cell(rowNo, 1).SetValue("Name");
                                td.Cell(rowNo, 2).SetValue(header.name);
                                rowNo++;
                                i++;
                            }
                        }



                        if (item.incorrectHeaderItems != null && item.incorrectHeaderItems.Count > 0)
                        {
                            int i = 1;
                            foreach (var headerItem in item.incorrectHeaderItems)
                            {
                                string number = Helper.NumberToWords(i);
                                td.Cell(rowNo, 1).SetValue("Incorrect Header Item:");
                                rowNo++;
                                td.Cell(rowNo, 1).SetValue("Sequence Id");
                                td.Cell(rowNo, 2).SetValue(headerItem.name);
                                rowNo++;
                                i++;
                            }
                        }
                        rowNo++;
                    }
                }

                td.Columns().AdjustToContents();
                td.Column(1).Style.Font.Bold = true;
                workbook.SaveAs(filePath);
            }
            return fileName;
        }

        private string GenerateUserResponseExcel(string token, List<ParticipantTestViewModal> lstTestResult)
        {
            string folderPath = Path.Combine(projectRootFolder.ToString(), ConfigFile.ResourcesRootFolder, ConfigFile.TestResultsFolder);
            string fileName = "results-" + token + "-" + DateTime.UtcNow.ToString("o").Replace(".", "-").Replace(":", "-") + ".xlsx";

            List<ParticipantTestExcelViewModal> lstParticipantTestExcel = new List<ParticipantTestExcelViewModal>();
            foreach (var item in lstTestResult)
            {
                ParticipantTestExcelViewModal participantTestExcel = new ParticipantTestExcelViewModal();
                CommonFunctions.MatchAndMap(item, participantTestExcel);

                List<ExcelQuestion> excelQuestions = new List<ExcelQuestion>();
                foreach (var question in item.questions)
                {
                    ExcelQuestion excelQuestion = new ExcelQuestion();
                    CommonFunctions.MatchAndMap(item, excelQuestion);
                    excelQuestions.Add(excelQuestion);
                }
                participantTestExcel.questions = excelQuestions;
                lstParticipantTestExcel.Add(participantTestExcel);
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
                    participantQuestionScore.incorrectAttempts = new List<string>();
                    //participantQuestionScore.Attempts = ques.totalNoOfAttempts;

                    if (ques.interfaceTag == InterfaceTags.Gamification && ques.attemptedChoices != null)
                    {
                        foreach (var choice in ques.attemptedChoices)
                        {
                            participantQuestionScore.incorrectAttempts.Add(choice.item);
                        }
                    }
                    else if (ques.interfaceTag == InterfaceTags.Doppler && ques.incorrectTagsDNDPlain != null)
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
                        participantQuestionScore.incorrectHeaderItems = ques.incorrectHeaderItems;
                    }
                    else if (ques.interfaceTag == InterfaceTags.Rhymification)
                    {
                        foreach (var pairItem in ques.pairs.Where(x => x.isCorrect == false))
                        {
                            participantQuestionScore.incorrectAttempts.Add(pairItem.firstName + "/" + pairItem.secondName + ":" + (pairItem.givenAnswered != null ? pairItem.givenAnswered.ToString() : ""));
                        }
                    }

                    participantQuestionScore.SequenceId = ques.sequenceId;
                    participantQuestionScore.QuestionTitle = ques.promptEn;
                    participantQuestionScore.interfaceTag = ques.interfaceTag;
                    participantQuestionScores.Add(participantQuestionScore);
                }
            }

            List<ParticipantQuestionScore> questionsGroup1 = participantQuestionScores.GroupBy(t => new { SequenceId = t.SequenceId }, (key, g) => g.OrderByDescending(y => y.SequenceId).First()).OrderBy(x => x.SequenceId).ToList();

            List<ParticipantQuestionScore> questionsGroup = participantQuestionScores.GroupBy(t => new { SequenceId = t.SequenceId }, (key, g) => g.OrderByDescending(y => y.SequenceId).First()).ToList();

            var questionTitlesGroup = participantQuestionScores.GroupBy(t => new { SequenceId = t.SequenceId, QuestionTitle = t.QuestionTitle }, (key, g) => g.OrderByDescending(y => y.SequenceId).First()).OrderBy(x => x.SequenceId).ToList();


            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);
            var filePath = $"{folderPath}/" + fileName + "";

            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }

            var workbook = new XLWorkbook();

            string WorksheetTestDetails = "Test Details";


            workbook.AddWorksheet(WorksheetTestDetails);
            var td = workbook.Worksheet(WorksheetTestDetails);

            int collNo = 1;
            int rowNo = 1;
            if (lstTestResult != null && lstTestResult.Count > 0)
            {
                var resultTest = lstTestResult.FirstOrDefault();
                td.Cell(rowNo, 1).SetValue("Token");
                td.Cell(rowNo, 2).SetValue(resultTest.token);
                rowNo++;

                td.Cell(rowNo, 1).SetValue("Name");
                td.Cell(rowNo, 2).SetValue(resultTest.name);
                rowNo = rowNo + 2;

                td.Cell(rowNo, 1).SetValue("Additional Details:");
                rowNo++;

                td.Cell(rowNo, 1).SetValue("Timer");
                td.Cell(rowNo, 2).SetValue(resultTest.additionalDetails.timer != null ? (resultTest.additionalDetails.timer.isEnabled ? "Enabled" : "Disabled") : "Disabled");
                rowNo++;
                if (resultTest.additionalDetails.timer != null && resultTest.additionalDetails.timer.isEnabled)
                {
                    td.Cell(rowNo, 1).SetValue("Timer Minutes");
                    td.Cell(rowNo, 2).SetValue(resultTest.additionalDetails.timer.minutes);
                    rowNo++;

                    td.Cell(rowNo, 1).SetValue("Timer Seconds");
                    td.Cell(rowNo, 2).SetValue(resultTest.additionalDetails.timer.seconds);
                    rowNo++;
                }

                td.Cell(rowNo, 1).SetValue("Dead Line");
                td.Cell(rowNo, 2).SetValue(resultTest.additionalDetails.deadline != null ? (resultTest.additionalDetails.deadline.isEnabled ? "Enabled" : "Disabled") : "Disabled");
                rowNo++;

                if (resultTest.additionalDetails.deadline != null && resultTest.additionalDetails.deadline.isEnabled && resultTest.additionalDetails.deadline.dateTime != null)
                {
                    td.Cell(rowNo, 1).SetValue("Dead Line Date Time");
                    td.Cell(rowNo, 2).SetValue(resultTest.additionalDetails.deadline.dateTime.Value.ToString("o"));
                    rowNo++;
                }

                td.Cell(rowNo, 1).SetValue("Randomize Questions");
                td.Cell(rowNo, 2).SetValue(resultTest.additionalDetails.isRandomizeQuestions ? "True" : "False");
                rowNo++;

                td.Cell(rowNo, 1).SetValue("Randomize Choices");
                td.Cell(rowNo, 2).SetValue(resultTest.additionalDetails.isRandomizeChoices ? "True" : "False");
                rowNo++;

                td.Cell(rowNo, 1).SetValue("Reply Sound Limit");
                td.Cell(rowNo, 2).SetValue(resultTest.additionalDetails.replaySoundLimit);
                rowNo++;

                td.Cell(rowNo, 1).SetValue("Unlimited Reply");
                td.Cell(rowNo, 2).SetValue(resultTest.additionalDetails.isUnlimitedReplay ? "True" : "False");
                rowNo = rowNo + 2;

                td.Cell(rowNo, 1).SetValue("Questions");
                rowNo = rowNo + 2;

                foreach (var item in resultTest.questions)
                {
                    td.Cell(rowNo, 1).SetValue("promptEn");
                    td.Cell(rowNo, 2).SetValue(item.promptEn);
                    rowNo++;

                    td.Cell(rowNo, 1).SetValue("promptJa");
                    td.Cell(rowNo, 2).SetValue(item.promptJa);
                    rowNo++;

                    td.Cell(rowNo, 1).SetValue("Score");
                    td.Cell(rowNo, 2).SetValue(item.score);
                    rowNo++;

                    td.Cell(rowNo, 1).SetValue("Interface");
                    td.Cell(rowNo, 2).SetValue(item.interfaceTag.ToString());
                    rowNo++;

                    if (item.interfaceTag == InterfaceTags.Selector)
                    {
                        td.Cell(rowNo, 1).SetValue("Answer:");
                        td.Cell(rowNo, 2).SetValue((item.wordItem != null ? item.wordItem.name : null) + (item.answer != null ? "(" + item.answer.ToString() + ")" : ""));
                        rowNo = rowNo + 2;
                    }
                    else if (item.interfaceTag == InterfaceTags.Gamification)
                    {
                        td.Cell(rowNo, 1).SetValue("Answer:");
                        td.Cell(rowNo, 2).SetValue((item.wordItems != null ? item.wordItems.name : null) + (item.answer != null ? "(" + item.answer.ToString() + ")" : ""));
                        rowNo = rowNo + 2;
                    }
                    else if (item.interfaceTag == InterfaceTags.Rhymification)
                    {
                        if (item.pairs != null && item.pairs.Count > 0)
                        {

                            int i = 1;
                            foreach (var pair in item.pairs)
                            {
                                string number = Helper.NumberToWords(i);
                                td.Cell(rowNo, 1).SetValue(number + " Pair:");
                                rowNo++;
                                td.Cell(rowNo, 1).SetValue("First Name");
                                td.Cell(rowNo, 2).SetValue(pair.firstName);
                                rowNo++;

                                td.Cell(rowNo, 1).SetValue("Second Name");
                                td.Cell(rowNo, 2).SetValue(pair.secondName);
                                rowNo++;

                                td.Cell(rowNo, 1).SetValue("Rhymed");
                                td.Cell(rowNo, 2).SetValue(pair.isRhymed != null && Convert.ToBoolean(pair.isRhymed) ? "True" : "False");
                                rowNo++;
                                i++;
                            }
                        }
                        rowNo++;
                    }
                    else if (item.interfaceTag == InterfaceTags.Doppler)
                    {
                        td.Cell(rowNo, 1).SetValue("Source Item Name");
                        td.Cell(rowNo, 2).SetValue(item.sourceItem.name);
                        rowNo++;
                        if (item.targetItems != null && item.targetItems.Count > 0)
                        {
                            int i = 1;
                            foreach (var target in item.targetItems)
                            {
                                string number = Helper.NumberToWords(i);
                                td.Cell(rowNo, 1).SetValue(number + " Target Item:");
                                rowNo++;
                                td.Cell(rowNo, 1).SetValue("Name");
                                td.Cell(rowNo, 2).SetValue(target.name);
                                rowNo++;
                                i++;
                            }
                        }
                        if (item.incorrectTagsDNDPlain != null && item.incorrectTagsDNDPlain.Count > 0)
                        {
                            /*Currently commented*/

                            //td.Cell(rowNo, 1).SetValue(" Incorrect Tags DND Plain:");
                            //rowNo++;
                            //foreach (var ques in participantQuestionScores.Where(x => x.SequenceId == item.sequenceId && x.interfaceTag == item.interfaceTag))
                            //{
                            //    int attemptNo = 1;
                            //    foreach (var incorrect in ques.incorrectAttempts ?? Enumerable.Empty<string>())
                            //    {
                            //        td.Cell(rowNo, 1).SetValue("Incorrect Attempt " + attemptNo);
                            //        td.Cell(rowNo, 2).SetValue(incorrect);
                            //        rowNo++;
                            //        attemptNo = attemptNo + 1;
                            //    }
                            //    rowNo++;
                            //}

                            //int i = 1;
                            //foreach (var tag in item.incorrectTagsDNDPlain)
                            //{
                            //    string number = Helper.NumberToWords(i);
                            //    td.Cell(rowNo, 1).SetValue(number + " Incorrect Tags DND Plain:");
                            //    rowNo++;
                            //    td.Cell(rowNo, 1).SetValue("Sequence Id");
                            //    td.Cell(rowNo, 2).SetValue(tag.randomizedSequenceId);
                            //    rowNo++;
                            //    i++;
                            //}
                        }
                        rowNo++;
                    }
                    else if (item.interfaceTag == InterfaceTags.Buckets)
                    {
                        td.Cell(rowNo, 1).SetValue("First Header Name");
                        td.Cell(rowNo, 2).SetValue(item.firstHeader != null ? item.firstHeader.name : "");
                        rowNo++;

                        td.Cell(rowNo, 1).SetValue("Second Header Name");
                        td.Cell(rowNo, 2).SetValue(item.secondHeader != null ? item.secondHeader.name : "");
                        rowNo++;

                        td.Cell(rowNo, 1).SetValue("Third Header Name");
                        td.Cell(rowNo, 2).SetValue(item.thirdHeader != null ? item.thirdHeader.name : "");
                        rowNo++;

                        td.Cell(rowNo, 1).SetValue("Fourth Header Name");
                        td.Cell(rowNo, 2).SetValue(item.fourthHeader != null ? item.fourthHeader.name : "");
                        rowNo++;

                        if (item.firstHeaderItems != null && item.firstHeaderItems.Count > 0)
                        {
                            int i = 1;
                            foreach (var header in item.firstHeaderItems)
                            {
                                string number = Helper.NumberToWords(i);
                                td.Cell(rowNo, 1).SetValue("First Header Item:");
                                rowNo++;
                                td.Cell(rowNo, 1).SetValue("Name");
                                td.Cell(rowNo, 2).SetValue(header.name);
                                rowNo++;
                                i++;
                            }
                        }
                        if (item.secondHeaderItems != null && item.secondHeaderItems.Count > 0)
                        {
                            int i = 1;
                            foreach (var header in item.secondHeaderItems)
                            {
                                string number = Helper.NumberToWords(i);
                                td.Cell(rowNo, 1).SetValue("Second Header Item:");
                                rowNo++;
                                td.Cell(rowNo, 1).SetValue("Name");
                                td.Cell(rowNo, 2).SetValue(header.name);
                                rowNo++;
                                i++;
                            }
                        }
                        if (item.thirdHeaderItems != null && item.thirdHeaderItems.Count > 0)
                        {
                            int i = 1;
                            foreach (var header in item.thirdHeaderItems)
                            {
                                string number = Helper.NumberToWords(i);
                                td.Cell(rowNo, 1).SetValue("Third Header Item:");
                                rowNo++;
                                td.Cell(rowNo, 1).SetValue("Name");
                                td.Cell(rowNo, 2).SetValue(header.name);
                                rowNo++;
                                i++;
                            }
                        }
                        if (item.fourthHeaderItems != null && item.fourthHeaderItems.Count > 0)
                        {
                            int i = 1;
                            foreach (var header in item.fourthHeaderItems)
                            {
                                string number = Helper.NumberToWords(i);
                                td.Cell(rowNo, 1).SetValue("Fourth Header Item:");
                                rowNo++;
                                td.Cell(rowNo, 1).SetValue("Name");
                                td.Cell(rowNo, 2).SetValue(header.name);
                                rowNo++;
                                i++;
                            }
                        }

                        //if (item.unAttemptedTagsDNDBucket != null && item.unAttemptedTagsDNDBucket.Count > 0)
                        //{
                        //    int i = 1;
                        //    foreach (var tagsDNDBucket in item.unAttemptedTagsDNDBucket)
                        //    {
                        //        string number = Helper.NumberToWords(i);
                        //        td.Cell(rowNo, 1).SetValue(number + " Un Attempted Tags DND Bucket:");
                        //        rowNo++;
                        //        td.Cell(rowNo, 1).SetValue("Sequence Id");
                        //        td.Cell(rowNo, 2).SetValue(tagsDNDBucket.randomizedSequenceId);
                        //        rowNo++;
                        //        i++;
                        //    }
                        //}

                        if (item.incorrectHeaderItems != null && item.incorrectHeaderItems.Count > 0)
                        {
                            int i = 1;
                            foreach (var headerItem in item.incorrectHeaderItems)
                            {
                                string number = Helper.NumberToWords(i);
                                td.Cell(rowNo, 1).SetValue(number + " Incorrect Header Item:");
                                rowNo++;
                                td.Cell(rowNo, 1).SetValue("Name");
                                td.Cell(rowNo, 2).SetValue(headerItem.name);
                                rowNo++;
                                i++;
                            }
                        }
                        rowNo++;
                    }
                }

                td.Columns().AdjustToContents();
                td.Column(1).Style.Font.Bold = true;

                bool isSequenceIdZero = questionsGroup.Any(x => x.SequenceId == 0);
                if (isSequenceIdZero)
                {
                    questionsGroup.ForEach(x => x.SequenceId = (x.SequenceId + 1));
                }

                foreach (var item in questionsGroup)
                {
                    string WorksheetTitle = "Results-" + (item.SequenceId);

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
                            foreach (var incorrect in ques.incorrectAttempts ?? Enumerable.Empty<string>())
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


                            var allItems = ques.firstHeaderItems.Select(x => new DNDHeaderItem { SequenceId = x.sequenceId, Name = x.name })
                                .Concat(ques.secondHeaderItems?.Select(x => new DNDHeaderItem { SequenceId = x.sequenceId, Name = x.name }) ?? Enumerable.Empty<DNDHeaderItem>())
                                .Concat(ques.thirdHeaderItems?.Select(x => new DNDHeaderItem { SequenceId = x.sequenceId, Name = x.name }) ?? Enumerable.Empty<DNDHeaderItem>())
                                .Concat(ques.fourthHeaderItems?.Select(x => new DNDHeaderItem { SequenceId = x.sequenceId, Name = x.name }) ?? Enumerable.Empty<DNDHeaderItem>())
                                .Concat(ques.incorrectHeaderItems?.Select(x => new DNDHeaderItem { SequenceId = x.sequenceId, Name = x.name }) ?? Enumerable.Empty<DNDHeaderItem>());

                            List<string> lstIncorrectTags = new List<string>();
                            foreach (var tag in ques.incorrectTagsDNDBuckets ?? Enumerable.Empty<incorrectTagsDNDBucket>())
                            {
                                var bucketNo = tag.bucketNumber.GetValueOrDefault();
                                var randomizedSequenceId = tag.randomizedSequenceId;
                                var headerItem = allItems.Where(x => x.SequenceId == randomizedSequenceId).FirstOrDefault();

                                if (bucketNo == DNDBucketSerial.First)
                                {
                                    if (headerItem != null)
                                    {
                                        lstIncorrectTags.Add(headerItem.Name + "(first)");
                                    }
                                }
                                else if (bucketNo == DNDBucketSerial.Second)
                                {
                                    if (headerItem != null)
                                    {
                                        lstIncorrectTags.Add(headerItem.Name + "(second)");
                                    }
                                }
                                else if (bucketNo == DNDBucketSerial.Third)
                                {
                                    if (headerItem != null)
                                    {
                                        lstIncorrectTags.Add(headerItem.Name + "(third)");
                                    }
                                }
                                else if (bucketNo == DNDBucketSerial.Fourth)
                                {
                                    if (headerItem != null)
                                    {
                                        lstIncorrectTags.Add(headerItem.Name + "(fourth)");
                                    }
                                }
                            }

                            string incorrectTags = string.Join(", ", lstIncorrectTags);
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
            return fileName;
        }
        #endregion
    }
}
