using EQuiz.Objects;
using Extensions;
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
        public static UserTest CalculateFinalScore(UserTest response)
        {
            try
            {
                List<UserTestQuestion> userTestQuestions = new List<UserTestQuestion>();
                foreach (var item in response.questions)
                {
                    UserTestQuestion userTestQuestion = new UserTestQuestion();
                    //var question = userTest.questions.Where(x => x.sequenceId == item.randomizedSequenceId).FirstOrDefault();
                    //if (question != null)
                    //{
                        item.hasAnswered = true;
                        if (item.interfaceTag == InterfaceTags.Selector)
                        {
                            userTestQuestion = SelectorScoreCalculation(item);
                            userTestQuestions.Add(userTestQuestion);
                        }
                        else if (item.interfaceTag == InterfaceTags.Gamification)
                        {
                            userTestQuestion = GamificationScoreCalculation(item);
                            userTestQuestions.Add(userTestQuestion);
                        }
                        else if (item.interfaceTag == InterfaceTags.Rhymification)
                        {
                            userTestQuestion = RhymificationScoreCalculation(item);
                            userTestQuestions.Add(userTestQuestion);
                        }
                        else if (item.interfaceTag == InterfaceTags.Doppler)
                        {
                            userTestQuestion = DopplerScoreCalculation(item);
                            userTestQuestions.Add(userTestQuestion);
                        }
                        else if (item.interfaceTag == InterfaceTags.Buckets)
                        {
                            userTestQuestion = BucketsScoreCalculation(item);
                            userTestQuestions.Add(userTestQuestion);
                        }
                    //}
                    //else
                    //{
                        //item.gainScore = 0;
                        //item.isCorrect = false;
                    //}
                }
                if (userTestQuestions != null && userTestQuestions.Count > 0)
                {
                    response.questions = userTestQuestions;
                    response.isFinished = true;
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
        public static UserTestQuestion SelectorScoreCalculation(UserTestQuestion item)
        {
            if (!string.IsNullOrWhiteSpace(item.answer))
            {
                item.totalNoOfAttempts = 1;
            }
            if (item.wordItems!=null && !string.IsNullOrWhiteSpace(item.wordItems.name) && item.answer.ToLower() == item.wordItems.name.ToCharArray()[0].ToString().ToLower())
            {
                item.gainScore = item.score;
                item.isCorrect = true;
            }
            else
            {
                item.gainScore = 0;
                item.isCorrect = false;
                if (string.IsNullOrWhiteSpace(item.firstWrongAttempt))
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
        public static UserTestQuestion GamificationScoreCalculation(UserTestQuestion item)
        {
            var incorrect = item.attemptedChoices != null && item.attemptedChoices.Count > 0 ? item.attemptedChoices.Count : 0;
            var sdpia = 0.20M;
            decimal score = 0;
            if (string.IsNullOrWhiteSpace(item.answer))
            {
                score = 0;
            }
            else
            {
                score = Math.Max(item.score * (1 - (incorrect * sdpia)), 0);
            }

            item.gainScore = score;
            if (score > 0)
            {
                item.isCorrect = true;
            }

            item.totalNoOfAttempts = !string.IsNullOrWhiteSpace(item.answer) ? (item.attemptedChoices?.Count ?? 0) + 1 : (item.attemptedChoices?.Count ?? 0);

            if (string.IsNullOrWhiteSpace(item.firstWrongAttempt))
            {
                item.firstWrongAttempt = (item.attemptedChoices?.Count > 0) == true ? item.attemptedChoices.FirstOrDefault().item : "";
            }
            return item;
        }

        /// <summary>
        /// Function to calculate score against Rhymification Type Questions from user response
        /// </summary>
        /// <param name="response"></param>
        /// <param name="userTest"></param>
        /// <returns></returns>
        public static UserTestQuestion RhymificationScoreCalculation(UserTestQuestion item)
        {
            var correctAnsCount = 0;
            foreach (var pair in item.pairs)
            {
                var quesPair = item.pairs.Where(x => x.sequenceId == pair.sequenceId).FirstOrDefault();

                var givenanswer = item.answers != null && item.answers.Count > 0 ? item.answers.Where(x => x.randomizedSequenceId == pair.sequenceId).FirstOrDefault() : null;
                if (givenanswer != null && !string.IsNullOrWhiteSpace(givenanswer.chosenAnswer))
                {
                    pair.hasAnswered = true;
                    item.totalNoOfAttempts = 1;
                    item.answer = GetBool(givenanswer.chosenAnswer.ToLower()).ToString();
                    quesPair.givenAnswered = givenanswer.chosenAnswer;
                }
                if (givenanswer != null && quesPair.isRhymed == GetBool(givenanswer.chosenAnswer.ToLower()))
                {
                    correctAnsCount++;
                    pair.isCorrect = true;

                }
                else
                {
                    pair.isCorrect = false;
                    if (givenanswer != null && string.IsNullOrWhiteSpace(item.firstWrongAttempt) && string.IsNullOrWhiteSpace(item.firstWrongAttempt))
                    {
                        item.firstWrongAttempt = GetBool(givenanswer.chosenAnswer.ToLower()).ToString();
                    }
                }
            }
            if (correctAnsCount > 0)
            {
                item.isCorrect = true;
            }
            var score = item.score * (correctAnsCount / item.pairs.Count);
            item.gainScore = score;
            return item;
        }

        /// <summary>
        /// Function to calculate score against Doppler Type Questions from user response
        /// </summary>
        /// <param name="response"></param>
        /// <param name="userTest"></param>
        /// <returns></returns>
        public static UserTestQuestion DopplerScoreCalculation(UserTestQuestion item)
        {
            decimal score = 0.0M;
            if (item.targetTag?.Count > 0)
            {
                var incorrectAttempt = item.incorrectTagsDNDPlain != null && item.incorrectTagsDNDPlain.Count > 0 ? item.incorrectTagsDNDPlain.Count : 0;
                decimal sdpia = Math.Max((decimal) (1 / (item.targetItems != null && item.targetItems.Count > 0 ? item.targetItems.Count : 0.20M)), 0.20M);
                score = Math.Max(item.score * (1 - (incorrectAttempt * sdpia)), 0);
            }
            
            item.gainScore = score;
            if (score > 0)
            {
                item.isCorrect = true;
            }
            if ((item.incorrectTagsDNDPlain != null && item.incorrectTagsDNDPlain.Count > 0) || (item.targetItems != null && item.targetItems.Count > 0))
            {
                item.totalNoOfAttempts = (item.incorrectTagsDNDPlain?.Count ?? 0) + (item.targetItems?.Count ?? 0);
            }

            if ((item.incorrectTagsDNDPlain?.Count > 0) == true && string.IsNullOrWhiteSpace(item.firstWrongAttempt) && string.IsNullOrWhiteSpace(item.firstWrongAttempt))
            {
                //logic to get targetItem name on the basis of randomizedSeqId from incorrectTagsDNDPlain Object for firstWrongAttempt
                var randomizeSequenceId = item.incorrectTagsDNDPlain.FirstOrDefault().randomizedSequenceId;
                var targetItem = item.targetItems.Where(x => x.sequenceId == randomizeSequenceId).FirstOrDefault();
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
        public static UserTestQuestion BucketsScoreCalculation(UserTestQuestion item)
        {
            var totalAnswers = (item.firstHeaderItems != null && item.firstHeaderItems.Count > 0 ? item.firstHeaderItems.Count : 0) + (item.secondHeaderItems != null && item.secondHeaderItems.Count > 0 ? item.secondHeaderItems.Count : 0) + (item.thirdHeaderItems != null && item.thirdHeaderItems.Count > 0 ? item.thirdHeaderItems.Count : 0) + (item.fourthHeaderItems != null && item.fourthHeaderItems.Count > 0 ? item.fourthHeaderItems.Count : 0);
            var totalAvailableAnswers = totalAnswers + (item.incorrectHeaderItems != null && item.incorrectHeaderItems.Count > 0 ? item.incorrectHeaderItems.Count : 0);
            var totalCorrectUptilNow = totalAvailableAnswers - (item.unAttemptedTagsDNDBucket != null && item.unAttemptedTagsDNDBucket.Count > 0 ? item.unAttemptedTagsDNDBucket.Count : 0);

            decimal Score = 0.0M;

            if (totalCorrectUptilNow > 0)
            {
                decimal sdpia = Math.Max((decimal) (1 / totalAvailableAnswers), 0.20M);
                var incorrectAttempts = (item.incorrectTagsDNDBucket != null && item.incorrectTagsDNDBucket.Count > 0 ? item.incorrectTagsDNDBucket.Count : 0);
                var finalscore = Math.Max(item.score * (1 - (incorrectAttempts * sdpia)), 0);
                Score = finalscore * ((decimal) totalCorrectUptilNow / totalAnswers);
            }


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
                    var attemps = bucketAttemptsCount.Where(x => x.bucketNumber == bucket.bucketNumber.GetValueOrDefault()).FirstOrDefault().totalAttempts;
                    bucket.totalNoOfAttempts = attemps;
                }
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
                    var unAnswered = new List<UserAnswer>();
                    foreach (var ans in itemQuestion.pairs)
                    {
                        unAnswered.Add(new UserAnswer
                        {
                            randomizedSequenceId = ans.sequenceId,
                            chosenAnswer = pairAnswers.UnAttempted.ToString()
                        });
                    }
                    itemQuestion.answers = unAnswered;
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
                    foreach (var headerItems in itemQuestion.firstHeaderItems ?? new List<FirstHeaderItem>())
                    {
                        unAttemptedTagsDNDBucket.randomizedSequenceId = headerItems.sequenceId;
                        unAttemptedTagsDNDBuckets.Add(unAttemptedTagsDNDBucket);
                    }
                    foreach (var headerItems in itemQuestion.secondHeaderItems ?? new List<SecondHeaderItem>())
                    {
                        unAttemptedTagsDNDBucket.randomizedSequenceId = headerItems.sequenceId;
                        unAttemptedTagsDNDBuckets.Add(unAttemptedTagsDNDBucket);
                    }
                    foreach (var headerItems in itemQuestion.thirdHeaderItems ?? new List<ThirdHeaderItem>())
                    {
                        unAttemptedTagsDNDBucket.randomizedSequenceId = headerItems.sequenceId;
                        unAttemptedTagsDNDBuckets.Add(unAttemptedTagsDNDBucket);
                    }
                    foreach (var headerItems in itemQuestion.fourthHeaderItems ?? new List<FourthHeaderItem>())
                    {
                        unAttemptedTagsDNDBucket.randomizedSequenceId = headerItems.sequenceId;
                        unAttemptedTagsDNDBuckets.Add(unAttemptedTagsDNDBucket);
                    }
                    foreach (var headerItems in itemQuestion.incorrectHeaderItems ?? new List<IncorrectHeaderItem>())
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
                                destinationProperty.SetValue(destination, ((InterfaceTags) (sourceProperty.GetValue(source, null))).ToDescription(), null);
                            }
                            //var msg = ex.Message;
                        }
                    }
                }
            }
        }

        public static void EnrichRequiredFields(TestDto test)
        {
            if(test == null || test.questions == null)
            {
                return;
            }
            foreach (var question in test.questions)
            {
                if (question.interfaceTag == InterfaceTags.Buckets)
                {
                    question.secondHeaderItems = question.secondHeaderItems != null ? question.secondHeaderItems : new List<SecondHeaderItem>();
                    question.thirdHeaderItems = question.thirdHeaderItems != null ? question.thirdHeaderItems : new List<ThirdHeaderItem>();
                    question.fourthHeaderItems = question.fourthHeaderItems != null ? question.fourthHeaderItems : new List<FourthHeaderItem>();
                    question.incorrectHeaderItems = question.incorrectHeaderItems != null ? question.incorrectHeaderItems : new List<IncorrectHeaderItem>();
                }
                if (question.interfaceTag == InterfaceTags.Doppler)
                {
                    question.targetItems = question.targetItems != null ? question.targetItems : new List<TargetItem>();
                }
            }
        }


        public static Question RemoveAduoClipFromQuestion(Question question)
        {
            if (question != null && question.interfaceTag == InterfaceTags.Selector)
            {
                if (question.wordItems != null)
                {
                    question.wordItems.audioClip = null;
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

        public static bool GetBool(string condition)
        {
            if (string.IsNullOrWhiteSpace(condition) || condition.ToLower() == "false" || condition.ToLower() == "undefined" || condition.ToLower() == "no")
            {
                return false;
            }
            else
            {
                return true;
            }

        }
    }
}
