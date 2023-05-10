using EQuiz.Objects;
using Microsoft.Extensions.Logging;
using System.Linq;
using System.Net.WebSockets;
using System.Reflection;

namespace EQuiz.BAL.Utils
{
    public static class CommonFunctions
    {

        /// <summary>
        /// Function to calculate scores against user response
        /// </summary>
        /// <param name="response"></param>
        /// <param name="userTest"></param>
        /// <returns></returns>
        public static UserTest CalculateFinalScore(UserTest response, UserTest userTest)
        {
            try
            {
                List<UserTestQuestion> userTestQuestions = new List<UserTestQuestion>();
                foreach (var item in response.questions)
                {
                    UserTestQuestion userTestQuestion = new UserTestQuestion();
                    var question = userTest.questions.Where(x => x.sequenceId == item.randomizedSequenceId).FirstOrDefault();
                    if (question != null)
                    {
                        item.hasAnswered = true;
                        if (item.interfaceTag == InterfaceTags.Selector)
                        {
                            userTestQuestion = SelectorScoreCalculation(item, question);
                            userTestQuestions.Add(userTestQuestion);
                        }
                        else if (item.interfaceTag == InterfaceTags.Gamification)
                        {
                            userTestQuestion = GamificationScoreCalculation(item, question);
                            userTestQuestions.Add(userTestQuestion);
                        }
                        else if (item.interfaceTag == InterfaceTags.Rhymification)
                        {
                            userTestQuestion = RhymificationScoreCalculation(item, question);
                            userTestQuestions.Add(userTestQuestion);
                        }
                        else if (item.interfaceTag == InterfaceTags.Doppler)
                        {
                            userTestQuestion = DopplerScoreCalculation(item, question);
                            userTestQuestions.Add(userTestQuestion);
                        }
                        else if (item.interfaceTag == InterfaceTags.Buckets)
                        {
                            userTestQuestion = BucketsScoreCalculation(item, question);
                            userTestQuestions.Add(userTestQuestion);
                        }
                    }
                    else
                    {
                        item.gainScore = 0;
                        item.isCorrect = false;
                    }
                }
                if (userTestQuestions != null && userTestQuestions.Count > 0)
                {
                    response.questions = userTestQuestions;
                }
                return response;
            }
            catch (Exception ex)
            {
                var msg = ex.Message;
                return response;
            }
        }

        /// <summary>
        /// Function to calculate score against Selector Type Questions from user response
        /// </summary>
        /// <param name="response"></param>
        /// <param name="userTest"></param>
        /// <returns></returns>
        public static UserTestQuestion SelectorScoreCalculation(UserTestQuestion item, UserTestQuestion question)
        {
            if (!string.IsNullOrWhiteSpace(item.answer))
            {
                item.totalNoOfAttempts = (question.totalNoOfAttempts != null ? question.totalNoOfAttempts : 0) + 1;
            }
            if (!string.IsNullOrWhiteSpace(question.wordItem.name) && item.answer.ToLower() == question.wordItem.name.ToCharArray()[0].ToString().ToLower())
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
            return item;
        }

        /// <summary>
        /// Function to calculate score against Gamification Type Questions from user response
        /// </summary>
        /// <param name="response"></param>
        /// <param name="userTest"></param>
        /// <returns></returns>
        public static UserTestQuestion GamificationScoreCalculation(UserTestQuestion item, UserTestQuestion question)
        {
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

            item.totalNoOfAttempts = !string.IsNullOrWhiteSpace(item.answer) ? item.attemptedChoices.Count + 1 : item.attemptedChoices.Count;

            if (string.IsNullOrWhiteSpace(question.firstWrongAttempt))
            {
                item.firstWrongAttempt = item.attemptedChoices.Count > 0 ? item.attemptedChoices.FirstOrDefault().item : "";
            }
            return item;
        }

        /// <summary>
        /// Function to calculate score against Rhymification Type Questions from user response
        /// </summary>
        /// <param name="response"></param>
        /// <param name="userTest"></param>
        /// <returns></returns>
        public static UserTestQuestion RhymificationScoreCalculation(UserTestQuestion item, UserTestQuestion question)
        {
            var correctAnsCount = 0;
            foreach (var pair in item.pairs)
            {
                var quesPair = question.pairs.Where(x => x.sequenceId == pair.sequenceId).FirstOrDefault();

                var givenanswer = item.answers != null && item.answers.Count > 0 ? item.answers.Where(x => x.randomizedSequenceId == pair.sequenceId).FirstOrDefault() : null;
                if (givenanswer != null && !string.IsNullOrWhiteSpace(givenanswer.chosenAnswer))
                {
                    pair.hasAnswered = true;
                    item.totalNoOfAttempts = (question.totalNoOfAttempts != null ? question.totalNoOfAttempts : 0) + 1;
                    item.answer = GetBool(givenanswer.chosenAnswer.ToLower()).ToString();
                }
                if (givenanswer != null && quesPair.isRhymed == GetBool(givenanswer.chosenAnswer.ToLower()))
                {
                    correctAnsCount++;
                    pair.isCorrect = true;

                }
                else
                {
                    pair.isCorrect = false;
                    if (givenanswer != null && string.IsNullOrWhiteSpace(question.firstWrongAttempt) && string.IsNullOrWhiteSpace(item.firstWrongAttempt))
                    {
                        item.firstWrongAttempt = GetBool(givenanswer.chosenAnswer.ToLower()).ToString();
                    }
                }
            }
            if (correctAnsCount > 0)
            {
                item.isCorrect = true;
            }
            var score = question.score * (correctAnsCount / question.pairs.Count);
            item.gainScore = score;
            return item;
        }

        /// <summary>
        /// Function to calculate score against Doppler Type Questions from user response
        /// </summary>
        /// <param name="response"></param>
        /// <param name="userTest"></param>
        /// <returns></returns>
        public static UserTestQuestion DopplerScoreCalculation(UserTestQuestion item, UserTestQuestion question)
        {
            var incorrectAttempt = item.incorrectTagsDNDPlain != null && item.incorrectTagsDNDPlain.Count > 0 ? item.incorrectTagsDNDPlain.Count : 0;
            decimal sdpia = (decimal)Math.Max(1 / (question.targetItems != null && question.targetItems.Count > 0 ? question.targetItems.Count : 0), 0.20);
            var score = Math.Max(question.score * (1 - (incorrectAttempt * sdpia)), 0);
            question.gainScore = score;
            if (score > 0)
            {
                item.isCorrect = true;
            }
            if ((item.incorrectTagsDNDPlain != null && item.incorrectTagsDNDPlain.Count > 0) || (question.targetItems != null && question.targetItems.Count > 0))
            {
                item.totalNoOfAttempts = question.incorrectTagsDNDPlain.Count + question.targetItems.Count;
            }

            if (string.IsNullOrWhiteSpace(question.firstWrongAttempt) && string.IsNullOrWhiteSpace(item.firstWrongAttempt))
            {
                //logic to get targetItem name on the basis of randomizedSeqId from incorrectTagsDNDPlain Object for firstWrongAttempt
                var randomizeSequenceId = item.incorrectTagsDNDPlain.FirstOrDefault().randomizedSequenceId;
                var targetItem = question.targetItems.Where(x => x.sequenceId == randomizeSequenceId).FirstOrDefault();
                var name = targetItem != null && !string.IsNullOrWhiteSpace(targetItem.name) ? targetItem.name : "";
                item.firstWrongAttempt = name;
            }
            return item;
        }

        /// <summary>
        /// Function to calculate score against Buckets Type Questions from user response
        /// </summary>
        /// <param name="response"></param>
        /// <param name="userTest"></param>
        /// <returns></returns>
        public static UserTestQuestion BucketsScoreCalculation(UserTestQuestion item, UserTestQuestion question)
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

            if (item.incorrectTagsDNDBucket != null && item.incorrectTagsDNDBucket.Count > 0)
            {
                var bucketAttemptsCount = item.incorrectTagsDNDBucket.GroupBy(d => d.bucketNumber).
                Select(g => new
                {
                    bucketNumber = g.Key,
                    totalAttempts = g.Count(),
                });
                foreach (var bucket in item.incorrectTagsDNDBucket)
                {
                    var attemps = bucketAttemptsCount.Where(x => x.bucketNumber == bucket.bucketNumber).FirstOrDefault().totalAttempts;
                    bucket.totalNoOfAttempts = attemps;
                }
            }
            if (string.IsNullOrWhiteSpace(question.firstWrongAttempt) && string.IsNullOrWhiteSpace(item.firstWrongAttempt))
            {
                item.firstWrongAttempt = item.incorrectTagsDNDBucket.FirstOrDefault().randomizedSequenceId.ToString();
            }
            return item;
        }

        /// <summary>
        /// This function is to add dummy data against questions before force submission of the test.
        /// </summary>
        /// <param name="questions"></param>
        /// <returns></returns>
        public static List<UserTestQuestion> QuestionsForceSubmission(List<UserTestQuestion> questions)
        {
            foreach (var itemQuestion in questions)
            {
                if (itemQuestion.interfaceTag == InterfaceTags.Selector)
                {
                    itemQuestion.answer = string.Empty;
                }
                else if (itemQuestion.interfaceTag == InterfaceTags.Gamification)
                {
                    itemQuestion.answer = string.Empty;
                }
                else if (itemQuestion.interfaceTag == InterfaceTags.Rhymification)
                {
                    foreach (var ans in itemQuestion.answers)
                    {
                        ans.chosenAnswer = pairAnswers.UnAttempted.ToString();
                    }
                }
                else if (itemQuestion.interfaceTag == InterfaceTags.Doppler)
                {
                    List<UserUnAttemptedTagsDNDPlain> userUnAttemptedTagsDNDPlains = new List<UserUnAttemptedTagsDNDPlain>();
                    UserUnAttemptedTagsDNDPlain userUnAttemptedTagsDNDPlain = new UserUnAttemptedTagsDNDPlain();
                    foreach (var targetItem in itemQuestion.targetItems)
                    {
                        userUnAttemptedTagsDNDPlain.randomizedSequenceId = targetItem.sequenceId;
                        userUnAttemptedTagsDNDPlains.Add(userUnAttemptedTagsDNDPlain);
                    }
                    itemQuestion.unAttemptedTagsDNDPlain = userUnAttemptedTagsDNDPlains;
                    itemQuestion.targetTag = null;
                    itemQuestion.incorrectTagsDNDPlain = null;
                }
                else if (itemQuestion.interfaceTag == InterfaceTags.Buckets)
                {
                    List<unAttemptedTagsDNDBucket> unAttemptedTagsDNDBuckets = new List<unAttemptedTagsDNDBucket>();
                    unAttemptedTagsDNDBucket unAttemptedTagsDNDBucket = new unAttemptedTagsDNDBucket();
                    foreach (var headerItems in itemQuestion.firstHeaderItems)
                    {
                        unAttemptedTagsDNDBucket.randomizedSequenceId = headerItems.sequenceId;
                        unAttemptedTagsDNDBuckets.Add(unAttemptedTagsDNDBucket);
                    }
                    foreach (var headerItems in itemQuestion.secondHeaderItems)
                    {
                        unAttemptedTagsDNDBucket.randomizedSequenceId = headerItems.sequenceId;
                        unAttemptedTagsDNDBuckets.Add(unAttemptedTagsDNDBucket);
                    }
                    foreach (var headerItems in itemQuestion.thirdHeaderItems)
                    {
                        unAttemptedTagsDNDBucket.randomizedSequenceId = headerItems.sequenceId;
                        unAttemptedTagsDNDBuckets.Add(unAttemptedTagsDNDBucket);
                    }
                    foreach (var headerItems in itemQuestion.fourthHeaderItems)
                    {
                        unAttemptedTagsDNDBucket.randomizedSequenceId = headerItems.sequenceId;
                        unAttemptedTagsDNDBuckets.Add(unAttemptedTagsDNDBucket);
                    }
                    foreach (var headerItems in itemQuestion.incorrectHeaderItems)
                    {
                        unAttemptedTagsDNDBucket.randomizedSequenceId = headerItems.sequenceId;
                        unAttemptedTagsDNDBuckets.Add(unAttemptedTagsDNDBucket);
                    }

                    itemQuestion.unAttemptedTagsDNDBucket = unAttemptedTagsDNDBuckets;
                }
            }
            return questions;
        }

        /// <summary>
        /// Function to map objects from one list to another lists Objects
        /// </summary>
        /// <param name="response"></param>
        /// <param name="userTest"></param>
        /// <returns></returns>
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
                            if (sourceProperty.Name == "interfaceTag")
                            {
                                destinationProperty.SetValue(destination, sourceProperty.GetValue(source, null).ToString(), null);
                            }
                            //var msg = ex.Message;
                        }
                    }
                }
            }
        }

        public static bool GetBool(string condition)
        {
            return condition.ToLower() == "yes";
        }

        public static Question RemoveAduoClipFromQuestion(Question question)
        {
            if (question != null && question.interfaceTag == InterfaceTags.Selector)
            {
                if (question.wordItem != null)
                {
                    question.wordItem.audioClip = null;
                }

            }
            else if (question != null && question.interfaceTag == InterfaceTags.Gamification)
            {
                if (question.wordItems != null)
                {
                    question.wordItems.audioClip = null;
                }
            }
            else if (question != null && question.interfaceTag == InterfaceTags.Rhymification)
            {
                if (question.pairs != null && question.pairs.Count > 0)
                {
                    question.pairs.ForEach(s => s.firstAudioClip = null);
                    question.pairs.ForEach(s => s.secondAudioClip = null);
                }
            }
            else if (question != null && question.interfaceTag == InterfaceTags.Doppler)
            {
                if (question.targetItems != null && question.targetItems.Count > 0)
                {
                    question.targetItems.ForEach(s => s.audioClip = null);
                }

                if (question.sourceItem != null)
                {
                    question.sourceItem.audioClip = null;
                }
            }
            else if (question != null && question.interfaceTag == InterfaceTags.Buckets)
            {
                if (question.firstHeader != null)
                {
                    question.firstHeader.audioClip = null;
                }

                if (question.secondHeader != null)
                {
                    question.secondHeader.audioClip = null;
                }

                if (question.thirdHeader != null)
                {
                    question.thirdHeader.audioClip = null;
                }

                if (question.fourthHeader != null)
                {
                    question.fourthHeader.audioClip = null;
                }

                if (question.firstHeaderItems != null)
                {
                    question.firstHeaderItems.ForEach(s => s.audioClip = null);
                }

                if (question.secondHeaderItems != null)
                {
                    question.secondHeaderItems.ForEach(s => s.audioClip = null);
                }

                if (question.thirdHeaderItems != null)
                {
                    question.thirdHeaderItems.ForEach(s => s.audioClip = null);
                }

                if (question.fourthHeaderItems != null)
                {
                    question.fourthHeaderItems.ForEach(s => s.audioClip = null);
                }

                if (question.incorrectHeaderItems != null)
                {
                    question.incorrectHeaderItems.ForEach(s => s.audioClip = null);
                }

                if (question.secondHeaderItems != null)
                {
                    question.secondHeaderItems.ForEach(s => s.audioClip = null);
                }

                if (question.thirdHeaderItems != null)
                {
                    question.thirdHeaderItems.ForEach(s => s.audioClip = null);
                }

                if (question.fourthHeaderItems != null)
                {
                    question.fourthHeaderItems.ForEach(s => s.audioClip = null);
                }
            }
            return question;
        }
    }
}
