using EQuiz.Objects;
using Microsoft.Extensions.Logging;
using System.Linq;
using System.Net.WebSockets;
using System.Reflection;

namespace EQuiz.BAL.Utils
{
    public static class CommonFunctions
    {
        public static readonly ILogger _logger;
        public static void MatchAndMap<TSource, TDestination>(this TSource source, TDestination destination)
            where TSource : class, new()
            where TDestination : class, new()
        {
            if (source != null && destination != null)
            {
                List<PropertyInfo> sourceProperties = source.GetType().GetProperties().ToList<PropertyInfo>();
                List<PropertyInfo> destinationProperties = destination.GetType().GetProperties().ToList<PropertyInfo>();

                foreach (PropertyInfo sourceProperty in sourceProperties)
                {
                    PropertyInfo destinationProperty = destinationProperties.Find(item => item.Name == sourceProperty.Name);

                    if (destinationProperty != null)
                    {
                        try
                        {
                            destinationProperty.SetValue(destination, sourceProperty.GetValue(source, null), null);
                        }
                        catch (Exception ex)
                        {
                            var msg = ex.Message;
                        }
                    }
                }
            }
        }

        public static bool GetBool(string condition)
        {
            return condition.ToLower() == "yes";
        }

        public static UserTest CalculateFinalScore(UserTest response, UserTest userTest)
        {
            try
            {
                _logger.LogInformation("CalculateFinalScore response:: " + response + " ::UserTest:: " + userTest);
                foreach (var item in response.questions)
                {
                    var question = userTest.questions.Where(x => x.randomizedSequenceId == item.sequenceId).FirstOrDefault();
                    if (question != null)
                    {
                        item.hasAnswered = true;
                        if (item.interfaceTag == InterfaceTags.Selector)
                        {
                            if (!string.IsNullOrWhiteSpace(item.answer))
                            {
                                _logger.LogInformation("CalculateFinalScore Selector Answer:: " + item.answer);

                                //item.hasAnswered = true;
                                item.totalNoOfAttempts = (question.totalNoOfAttempts != null ? question.totalNoOfAttempts : 0) + 1;
                            }
                            if (!string.IsNullOrWhiteSpace(question.wordItem.name) && item.answer == question.wordItem.name.ToCharArray()[0].ToString())
                            {
                                item.gainScore = question.score;
                                item.isCorrect = true;
                            }
                            else
                            {
                                item.gainScore = 0;
                                item.isCorrect = false;
                                if (string.IsNullOrWhiteSpace(question.firstWrongAttempt))
                                {
                                    item.firstWrongAttempt = item.answer;
                                }
                            }
                        }
                        else if (item.interfaceTag == InterfaceTags.Gamification)
                        {
                            _logger.LogInformation("CalculateFinalScore Gamification Answer:: " + item.answer);
                            var incorrect = item.attemptedChoices != null && item.attemptedChoices.Count > 0 ? item.attemptedChoices.Count : 0;
                            var sdpia = question.score * (20 / 100);
                            decimal score = 0;
                            if (string.IsNullOrWhiteSpace(item.answer))
                            {
                                score = 0;
                            }
                            else
                            {
                                score = Math.Max(question.score * (1 - (incorrect * (20 / 100))), 0);
                            }

                            item.gainScore = score;
                            if (score > 0)
                            {
                                item.isCorrect = true;
                            }
                            if (incorrect > 0)
                            {
                                //item.hasAnswered = true;
                                item.totalNoOfAttempts = !string.IsNullOrWhiteSpace(item.answer) ? item.attemptedChoices.Count + 1 : item.attemptedChoices.Count;
                                //item.isCorrect = true;
                            }
                        }
                        else if (item.interfaceTag == InterfaceTags.Rhymification)
                        {
                            var correctAnsCount = 0;
                            foreach (var pair in item.pairs)
                            {
                                var quesPair = question.pairs.Where(x => x.sequenceId == pair.sequenceId).FirstOrDefault();

                                var givenanswer = item.answers != null && item.answers.Count > 0 ? item.answers.Where(x => x.randomizedSequenceId == pair.sequenceId).FirstOrDefault() : null;
                                if (givenanswer != null && !string.IsNullOrWhiteSpace(givenanswer.chosenAnswer))
                                {
                                    pair.hasAnswered = true;
                                    //item.hasAnswered = true;
                                    item.totalNoOfAttempts = (question.totalNoOfAttempts != null ? question.totalNoOfAttempts : 0) + 1;
                                    item.answer = CommonFunctions.GetBool(givenanswer.chosenAnswer.ToLower()).ToString();

                                    _logger.LogInformation("CalculateFinalScore Rhymification Answer:: " + item.answer + " ::Pair SequenceID:: " + pair.sequenceId);
                                }
                                if (givenanswer != null && quesPair.isRhymed == CommonFunctions.GetBool(givenanswer.chosenAnswer.ToLower()))
                                {
                                    correctAnsCount++;
                                    pair.isCorrect = true;

                                }
                                else
                                {
                                    pair.isCorrect = false;
                                    if (!Convert.ToBoolean(question.hasAnswered) && givenanswer != null)
                                    {
                                        item.firstWrongAttempt = CommonFunctions.GetBool(givenanswer.chosenAnswer.ToLower()).ToString();
                                    }
                                    //item.isCorrect = false;
                                }
                            }
                            if (correctAnsCount == question.pairs.Count)
                            {
                                item.isCorrect = true;
                            }
                            var score = question.score * (correctAnsCount / question.pairs.Count);
                            item.gainScore = score;
                        }
                        else if (item.interfaceTag == InterfaceTags.Doppler)
                        {

                            var targetTagCount = item.targetTag.Count;

                            var incorrectAttempt = item.incorrectTagsDNDPlain != null && item.incorrectTagsDNDPlain.Count > 0 ? item.incorrectTagsDNDPlain.Count : 0;
                            decimal sdpia = (decimal)Math.Max(1 / (item.targetItems != null && item.targetItems.Count > 0 ? item.targetItems.Count : 0), 0.20);
                            var score = Math.Max(question.score * (1 - (incorrectAttempt * sdpia)), 0);
                            question.gainScore = score;
                            if (score > 0)
                            {
                                item.isCorrect = true;
                            }
                            if (incorrectAttempt > 0 || (item.targetItems != null && item.targetItems.Count > 0))
                            {
                                //item.hasAnswered = true;
                                item.totalNoOfAttempts = question.incorrectTagsDNDPlain.Count + item.targetItems.Count;
                            }
                        }
                        else if (item.interfaceTag == InterfaceTags.Buckets)
                        {
                            var totalAnswers = (item.firstHeaderItems != null && item.firstHeaderItems.Count > 0 ? item.firstHeaderItems.Count : 0) + (item.secondHeaderItems != null && item.secondHeaderItems.Count > 0 ? item.secondHeaderItems.Count : 0) + (item.thirdHeaderItems != null && item.thirdHeaderItems.Count > 0 ? item.thirdHeaderItems.Count : 0) + (item.fourthHeaderItems != null && item.fourthHeaderItems.Count > 0 ? item.fourthHeaderItems.Count : 0);

                            var totalAvailableAnswers = totalAnswers + (item.incorrectHeaderItems != null && item.incorrectHeaderItems.Count > 0 ? item.incorrectHeaderItems.Count : 0);

                            var totalCorrect = totalAnswers + (item.incorrectHeaderItems != null && item.incorrectHeaderItems.Count > 0 ? item.incorrectHeaderItems.Count : 0) - (item.unAttemptedTagsDNDBucket != null && item.unAttemptedTagsDNDBucket.Count > 0 ? item.unAttemptedTagsDNDBucket.Count : 0);

                            decimal sdpia = (decimal)Math.Max(1 / totalAvailableAnswers, 0.20);

                            var incorrectAttempts = (item.incorrectTagsDNDBucket != null && item.incorrectTagsDNDBucket.Count > 0 ? item.incorrectTagsDNDBucket.Count : 0);

                            var finalscore = Math.Max(question.score * (1 - (incorrectAttempts * sdpia)), 0);
                            var Score = finalscore * (totalCorrect / totalAnswers);
                            item.gainScore = Score;
                            if (Score > 0)
                            {
                                item.isCorrect = true;
                            }
                            if (totalCorrect > 0)
                            {
                                //item.hasAnswered = true;
                                item.totalNoOfAttempts = (question.totalNoOfAttempts != null ? question.totalNoOfAttempts : 0) + 1;
                            }
                        }
                    }
                    else
                    {
                        item.gainScore = 0;
                        item.isCorrect = false;
                    }
                }
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogInformation("CalculateFinalScore Exception:: " + ex.StackTrace);
                return response;
            }
        }

        public static IEnumerable<T> IfThenElse<T>(this IEnumerable<T> elements, Func<bool> condition, Func<IEnumerable<T>, IEnumerable<T>> thenPath, Func<IEnumerable<T>, IEnumerable<T>> elsePath)
        {
            return condition()
                ? thenPath(elements)
                : elsePath(elements);
        }
    }
}
