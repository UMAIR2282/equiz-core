using EQuiz.Objects;
using EQuiz.BAL.Utils;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Collections;
using System.Reflection.Emit;
using static System.Net.Mime.MediaTypeNames;
using EQuiz.DAL.Models;

namespace EQuiz.BAL.Services;

public class ResultsService
{
    public static async Task<VisualizationResultsDto> GetVisualizationResults(TestsService _testsService, string token)
    {
        var lstTest = await _testsService.GetAsyncAllByToken(token);
        var index = 0;

        foreach (var test in lstTest.ToList())
        {
            //If deadline has been passed and test status is not finished then forcefully submit test with dummy data
            if (test != null && test?.isFinished == false && test?.additionalDetails?.deadline?.dateTime != null && test?.additionalDetails?.deadline?.dateTime <= DateTime.Now)
            {
                test.questions = CommonFunctions.QuestionsForceSubmission(test.questions);
                lstTest[index] = CommonFunctions.CalculateFinalScore(test);
                lstTest[index].finishedOn = DateTime.UtcNow;
                lstTest[index].isFinished = true;
                var testID = await _testsService.UpsertUserTestAsync(lstTest[index]);
            }
            index++;
        }

        AggregationService aggregationService = new AggregationService();
        aggregationService.AggregateOverAllPerformance(lstTest);
        Test testVisualized = await _testsService.GetAsyncByToken(token);
        var testDataVisualization = await aggregationService.AggregateQuestions(testVisualized);
        var questions = testDataVisualization?.QuestionAnalyzers?.Select(x => x.Question())?.ToList();

        return new VisualizationResultsDto
        {
            Submission = testDataVisualization?.Submission,
            TestName = testVisualized.name,
            OverallPerformance = testDataVisualization?.OverallPerformance,
            Questions = questions
        };

        /*
         TODOs:
            1. testDataVisualization.QuestionAnalyzers is a collection of `BaseAnalyzers`. We need to properly map these analyzers to the VisualizationResultsDto.Questions field
                1.1 Please take a look into the test data visualization response shared (for empty lists, we need to return these as empty list and not ignore in the response)
            2. Create and fill in the logic in the RhymificationAnalyzer.cs class for Rhymification mode
            3. Spread range (You already implemented this logic in your code so you are already aware):
                3.1 OverallPerformance.TotalScore, question.ScoreChart, labels need to have a unform distribution depending on the highest score precision:
                    If scores achieved are as follows = 2.31, 2.1,1.3 then we see we the highest precision score here has 2 decimal places so we need to populate everything in range [1.30, 1.31, 1 .32, ....., 2.31] for labels
                    Highest preision supported is 2 Decimal Places only: If any score more than 2 decimal places, please round it off to two decimal places before applying above logic so we NEVER have a range as big as [1.300, 1.301...] as it will be too long
                3.2 TotalNumberOfAttempts field must have range uniformly distributed as well such as if totalNumberOfAttempts are as follows = 5, 2,9,11 then the range of labels would be [2,3,4,5,6,7,8,9,10,11].
         */
    }
}