using EQuiz.Objects;
using EQuiz.BAL.Utils;
using System.Collections.Generic;
using Xunit;

namespace EQuiz.Tests
{
    public class CalculateFinalScoreTests
    {
        [Fact]
        public void Selector_QuestionWithCorrectAnswer_ReturnsCorrectScore()
        {
            // Arrange
            var response = new UserTest
            {
                questions = new List<UserTestQuestion>
                {
                    new UserTestQuestion
                    {
                        sequenceId = 1,
                        randomizedSequenceId = 1,
                        interfaceTag = InterfaceTags.Selector,
                        answer = "c",
                        score = 10,
                        wordItems = new WordItems
                        {
                            name = "correctAnswer"
                        }
                    }
                }
            };

            var userTest = new UserTest
            {
                questions = new List<UserTestQuestion>
                {
                    new UserTestQuestion
                    {
                        sequenceId = 1,
                        interfaceTag = InterfaceTags.Selector,
                        score = 10,
                        wordItems = new WordItems
                        {
                            name = "correctAnswer"
                        }
                    }
                }
            };

            // Act
            var result = CommonFunctions.CalculateFinalScore(response);

            // Assert
            Assert.NotNull(result.questions);
            Assert.NotEqual(0, result.questions.Count);
            Assert.True(result.questions[0].isCorrect);
            Assert.Equal(10, result.questions[0].gainScore);
        }

        [Fact]
        public void Selector_QuestionWithWrongAnswer_ReturnsZeroScore()
        {
            // Arrange
            var response = new UserTest
            {
                questions = new List<UserTestQuestion>
                {
                    new UserTestQuestion
                    {
                        sequenceId = 1,
                        interfaceTag = InterfaceTags.Selector,
                        answer = "wrongAnswer"
                    }
                }
            };

            var userTest = new UserTest
            {
                questions = new List<UserTestQuestion>
                {
                    new UserTestQuestion
                    {
                        sequenceId = 1,
                        wordItems = new WordItems
                        {
                            name = "correctAnswer"
                        }
                    }
                }
            };

            // Act
            var result = CommonFunctions.CalculateFinalScore(response);

            // Assert
            Assert.NotNull(result.questions);
            Assert.NotEqual(0, result.questions.Count);
            Assert.False(result.questions[0].isCorrect);
            Assert.Equal(0, result.questions[0].gainScore);
        }

        [Fact]
        public void Selector_QuestionWithEmptyAnswer_ReturnsZeroScore()
        {
            // Arrange
            var response = new UserTest
            {
                questions = new List<UserTestQuestion>
                {
                    new UserTestQuestion
                    {
                        sequenceId = 1,
                        interfaceTag = InterfaceTags.Selector,
                        answer = ""
                    }
                }
            };

            var userTest = new UserTest
            {
                questions = new List<UserTestQuestion>
                {
                    new UserTestQuestion
                    {
                        sequenceId = 1,
                        wordItems = new WordItems
                        {
                            name = "correctAnswer"
                        }
                    }
                }
            };

            // Act
            var result = CommonFunctions.CalculateFinalScore(response);

            // Assert
            Assert.NotNull(result.questions);
            Assert.NotEqual(0, result.questions.Count);
            Assert.False(result.questions[0].isCorrect);
            Assert.Equal(0, result.questions[0].gainScore);
        }

        [Fact]
        public void Selector_QuestionNotFound_ReturnsZeroScore()
        {
            // Arrange
            var response = new UserTest
            {
                questions = new List<UserTestQuestion>
                {
                    new UserTestQuestion
                    {
                        sequenceId = 1,
                        interfaceTag = InterfaceTags.Selector,
                        answer = "correctAnswer"
                    }
                }
            };

            var userTest = new UserTest
            {
                questions = new List<UserTestQuestion>
                {
                    new UserTestQuestion
                    {
                        sequenceId = 2,
                        wordItems = new WordItems
                        {
                            name = "correctAnswer"
                        }
                    }
                }
            };

            // Act
            var result = CommonFunctions.CalculateFinalScore(response);

            // Assert
            Assert.NotNull(result.questions);
            Assert.NotEqual(0, result.questions.Count);
            Assert.False(result.questions[0].isCorrect);
            Assert.Equal(0, result.questions[0].gainScore);
        }
    }
}