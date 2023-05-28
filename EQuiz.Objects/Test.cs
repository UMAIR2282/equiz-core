using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Xml.Linq;
using System.ComponentModel;
using EQuiz.Objects.Serializers;

namespace EQuiz.Objects
{
    // Root myDeserializedClass = JsonConvert.DeserializeObject<Root>(myJsonResponse);

    [BsonCollection("QuestionModes")]
    public class QuestionMode
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }
        public string? tag { get; set; }
        public string? name { get; set; }
    }

    #region Admin Test Region

    [BsonCollection("Tests")]
    public class Test
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }
        public string? name { get; set; }
        public string? token { get; set; }
        public DateTime? lastModifiedDate { get; set; }

        public DateTime? createdDate { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        [BsonElement("UserId")]
        public string? UserId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public AdditionalDetails? additionalDetails { get; set; }

        //[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<Question>? questions { get; set; }
    }

    public class TestDetail
    {
        public string? name { get; set; }
        public string? token { get; set; }
        public AdditionalDetails? additionalDetails { get; set; }
        public List<FrontEndQuestionDTO>? questions { get; set; }
    }

    public class AdditionalDetails
    {

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Timer? timer { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Deadline? deadline { get; set; }
        public bool isRandomizeQuestions { get; set; }
        public bool isRandomizeChoices { get; set; }
        public int replaySoundLimit { get; set; }
        public bool isUnlimitedReplay { get; set; }
    }

    public class Deadline
    {
        public bool isEnabled { get; set; }
        public DateTime? dateTime { get; set; }
    }

    public class Timer
    {
        public bool isEnabled { get; set; }
        public int minutes { get; set; }
        public int seconds { get; set; }
    }

    public enum InterfaceTags
    {
        Selector = 0,
        Gamification = 1,
        Rhymification = 2,
        [Description("Drag n Drop Plain")]
        Doppler = 3,
        [Description("Drag n Drop Bucket")]
        Buckets = 4
    }

    public enum pairAnswers
    {
        Yes,
        No,
        UnAttempted
    }

    [BsonCollection("AudioFiles")]
    public class AudioFiles
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }
        public string? audioClip { get; set; }
    }
    public class Question
    {
        public string? Id { get; set; }
        public int? sequenceId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? promptEn { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? promptJa { get; set; }
        public bool isRequired { get; set; }
        public decimal score { get; set; }

        [JsonConverter(typeof(InterfaceTagConverter))]
        [Column(TypeName = "nvarchar(512)")]
        public InterfaceTags interfaceTag { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public WordItem? wordItem { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public WordItems? wordItems { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<Pair>? pairs { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SourceItem? sourceItem { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public int? startingPos { get; set; } = null;
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public int? endingPos { get; set; } = null;
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool? isHideTheRest { get; set; } = null;

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<TargetItem>? targetItems { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public FirstHeader? firstHeader { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SecondHeader? secondHeader { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ThirdHeader? thirdHeader { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public FourthHeader? fourthHeader { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<FirstHeaderItem>? firstHeaderItems { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<SecondHeaderItem>? secondHeaderItems { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<ThirdHeaderItem>? thirdHeaderItems { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<FourthHeaderItem>? fourthHeaderItems { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<IncorrectHeaderItem>? incorrectHeaderItems { get; set; }
    }

    public class Pair
    {
        public int sequenceId { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? firstAudioClip { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? firstName { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? firstFileName { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? firstUrl { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? secondAudioClip { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? secondName { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? secondFileName { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? secondUrl { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? isRhymed { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? givenAnswered { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? hasAnswered { get; set; } = false;
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? isCorrect { get; set; }
    }

    public class WordItem
    {
        public int sequenceId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? audioClip { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? name { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? fileName { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? url { get; set; }
    }

    public class WordItems
    {
        public int sequenceId { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? audioClip { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? name { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? fileName { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? url { get; set; }
    }

    public class SourceItem
    {
        public int sequenceId { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? audioClip { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? fileName { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? name { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? url { get; set; }
    }

    public class TargetItem
    {
        public int sequenceId { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? audioClip { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? fileName { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? name { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? url { get; set; }
    }

    public class FirstHeader
    {
        public int sequenceId { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? audioClip { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? name { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? fileName { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? url { get; set; }
    }

    public class FirstHeaderItem : BucketQuestionsViewModel
    {
        public int sequenceId { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? audioClip { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? name { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? fileName { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? url { get; set; }
    }

    public class BucketQuestionsViewModel
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? participantId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? questionId { get; set; }
    }

    public class FourthHeader
    {
        public int sequenceId { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? audioClip { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? name { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? fileName { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? url { get; set; }
    }

    public class FourthHeaderItem : BucketQuestionsViewModel
    {
        public int sequenceId { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? audioClip { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? name { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? fileName { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? url { get; set; }
    }

    public class IncorrectHeaderItem
    {
        public int sequenceId { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? audioClip { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? name { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? fileName { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? url { get; set; }
    }

    public class SecondHeader
    {
        public int sequenceId { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? audioClip { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? name { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? fileName { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? url { get; set; }
    }

    public class SecondHeaderItem : BucketQuestionsViewModel
    {
        public int sequenceId { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? audioClip { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? name { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? fileName { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? url { get; set; }
    }

    public class ThirdHeader
    {
        public int sequenceId { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? audioClip { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? name { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? fileName { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? url { get; set; }
    }

    public class ThirdHeaderItem : BucketQuestionsViewModel
    {
        public int sequenceId { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? audioClip { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? name { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? fileName { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? url { get; set; }
    }

    public class TestViewModel
    {
        public string? name { get; set; }
        public string? token { get; set; }
        public DateTime? lastModifiedDate { get; set; }
    }

    public class TestHistoryViewModel
    {
        public string? testName { get; set; }
        public string? testToken { get; set; }
        public int? numCompletedQuestions { get; set; }
        public int? totalNumQuestions { get; set; }
        public decimal? score { get; set; }
        public decimal? maxScore { get; set; }
    }

    public class Submission
    {
        public long completed { get; set; } = 0;
        public long inProgress { get; set; } = 0;
    }

    public class OverallPerformance
    {
        public decimal? maxScore { get; set; }
        public decimal? averageScore { get; set; }
        public int? averageTime { get; set; }
        public AverageScoreByQuestion? averageScoreByQuestion { get; set; }
        //public TotalScore? totalScore { get; set; }
        public ScoreChart? totalScore { get; set; }
    }

    public class AverageScoreByQuestion
    {
        public const string LabelQuestionNumberFormat = "Q-{0}";
        public ICollection<decimal>? Data
        {
            get => TotalScoreByRandomizedSequenceId?.OrderBy(data => data.Key)?.Select(x => Math.Round(x.Value / TotalNumOfFinishedResponses, 2)).ToList() ?? null;
        }

        public ICollection<string>? Labels
        {
            get => TotalScoreByRandomizedSequenceId?.OrderBy(label => label.Key)?.Select(x => string.Format(LabelQuestionNumberFormat, (x.Key + 1).ToString())).ToList() ?? null;
        }

        [JsonIgnore]
        public int TotalNumOfFinishedResponses { get; set; }

        [JsonIgnore]
        public Dictionary<int, decimal>? TotalScoreByRandomizedSequenceId { get; set; }
    }

    public class TotalScore
    {
        private ICollection<decimal>? _scoreList;
        private ICollection<int>? _participantNum;

        public ICollection<int>? Data
        {
            get
            {
                if (ParticipantScoreByOccurence != null && _participantNum == null)
                {
                    _participantNum = ParticipantScoreByOccurence.Select(x => x.Count()).ToList();
                }
                return _participantNum;
            }
            set
            {
                if (value != null && _participantNum == null)
                {
                    _participantNum = value;
                }
            }
        }

        public ICollection<decimal>? Labels
        {
            get
            {
                if (_scoreList == null && ParticipantScoreByOccurence != null)
                {
                    _scoreList = ParticipantScoreByOccurence.Select(x => x.Key).ToList();
                }
                return _scoreList;
            }
            set
            {
                if (value != null && _scoreList == null)
                {
                    _scoreList = value;
                }
            }
        }

        [JsonIgnore]
        public IEnumerable<IGrouping<decimal, decimal>>? ParticipantScoreByOccurence { get; set; }
    }

    public class TestClassProps
    {
        public string? Name { get; set; }
        public string? YearStr { get; set; }
        public string? ClassStr { get; set; }
        public string? BlockStr { get; set; }
    }

    #endregion

    #region Front End Test Region

    [BsonCollection("UserTests")]
    public class UserTest
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        [BsonElement("TestId")]
        public string? TestId { get; set; }

        public string? name { get; set; }
        public string? token { get; set; }
        public DateTime? lastModifiedDate { get; set; }
        public DateTime? createdDate { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        [BsonElement("UserId")]
        public string? UserId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public AdditionalDetails? additionalDetails { get; set; }

        //[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<UserTestQuestion>? questions { get; set; }
        public bool? isFinished { get; set; } = false;
        public DateTime? finishedOn { get; set; }

    }
    public class UserTestViewModel
    {
        public UserTest? userTest { get; set; }
        public decimal? TotalScoregained { get; set; }

        public decimal AvergaeTimeSpent { get; set; } = 0;
    }

    public class UserTestQuestion : Question
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public int randomizedSequenceId { get; set; } = 0;
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool? hasAnswered { get; set; } = false;
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool hasUpdated { get; set; } = false;
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool? isCorrect { get; set; } = false;
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public decimal? gainScore { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<UserAttemptedChoices>? attemptedChoices { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        private string[]? RandomizedLetters;
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string[]? randomizedLetters
        {
            get { return RandomizedLetters; }
            set { RandomizedLetters = value; }
        }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? answer { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? firstWrongAttempt { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public int? totalNoOfAttempts { get; set; } = 0;
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<UserAnswer>? answers { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<UserUnAttemptedTagsDNDPlain>? unAttemptedTagsDNDPlain { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<UserSourceTag>? sourceTag { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<UserTargetTag>? targetTag { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<UserIncorrectTagsDNDPlain>? incorrectTagsDNDPlain { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<unAttemptedTagsDNDBucket>? unAttemptedTagsDNDBucket { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<firstHeaderTags>? firstHeaderTags { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<secondHeaderTags>? secondHeaderTags { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<thirdHeaderTags>? thirdHeaderTags { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<fourthHeaderTags>? fourthHeaderTags { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<incorrectTagsDNDBucket>? incorrectTagsDNDBucket { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? participantId { get; set; }
    }

    public class unAttemptedTagsDNDBucket
    {
        public int randomizedSequenceId { get; set; }
    }

    public class firstHeaderTags
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? randomizedSequenceId { get; set; }
    }
    public class secondHeaderTags
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? randomizedSequenceId { get; set; }
    }

    public class thirdHeaderTags
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? randomizedSequenceId { get; set; }
    }

    public class fourthHeaderTags
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? randomizedSequenceId { get; set; }
    }

    public class incorrectTagsDNDBucket : BucketQuestionsViewModel
    {
        public int randomizedSequenceId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public DNDBucketSerial? bucketNumber { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? totalNoOfAttempts { get; set; }
    }

    public class UserUnAttemptedTagsDNDPlain
    {
        public int randomizedSequenceId { get; set; }
    }

    public class UserSourceTag
    {
        public int randomizedSequenceId { get; set; }
    }

    public class UserTargetTag
    {
        public int randomizedSequenceId { get; set; }
    }

    public class UserIncorrectTagsDNDPlain
    {
        public int randomizedSequenceId { get; set; }
    }

    public class UserAnswer
    {
        public string? chosenAnswer { get; set; }
        public int randomizedSequenceId { get; set; }
    }

    public class UserAttemptedChoices
    {
        public string? item { get; set; }
    }



    #endregion

    // Root myDeserializedClass = JsonConvert.DeserializeObject<Root>(myJsonResponse);


    public class Answer
    {
        public string? chosenAnswer { get; set; }
        public int? randomizedSequenceId { get; set; }
    }

    public class ParticipantTestViewModal
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? id { get; set; }
        public string? token { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string? TestId { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string? UserId { get; set; }
        public AdditionalDetails? additionalDetails { get; set; }
        public DateTime finishedOn { get; set; }
        public bool isFinished { get; set; }
        public DateTime lastModifiedDate { get; set; }
        public DateTime createdDate { get; set; }
        public string? name { get; set; }
        public List<UserTestQuestion>? questions { get; set; }
        public List<Participant>? Participant { get; set; }
    }

    public class ParticipantQuestionScore
    {
        public decimal? score { get; set; }
        public decimal? gainScore { get; set; }
        public string? StudentId { get; set; }
        public int? Attempts { get; set; }
        public List<string>? incorrectAttempts { get; set; }
        public int? SequenceId { get; set; }
        public string? QuestionTitle { get; set; }
        public InterfaceTags? interfaceTag { get; set; }
        public List<incorrectTagsDNDBucket>? incorrectTagsDNDBuckets { get; set; }
        public List<FirstHeaderItem>? firstHeaderItems { get; set; }
        public List<SecondHeaderItem>? secondHeaderItems { get; set; }
        public List<ThirdHeaderItem>? thirdHeaderItems { get; set; }
        public List<FourthHeaderItem>? fourthHeaderItems { get; set; }
        public List<IncorrectHeaderItem>? incorrectHeaderItems { get; set; }
    }

    public class AttemptedChoice
    {
        public string? item { get; set; }
    }

    public class HeaderTags
    {
        public int? randomizedSequenceId { get; set; }
    }
    public class FirstHeaderTag
    {
        public int? randomizedSequenceId { get; set; }
    }

    //public class IncorrectTagsDNDBucket
    //{
    //    public int? randomizedSequenceId { get; set; }
    //    public string? BucketNumber { get; set; }
    //}

    public class IncorrectTagsDNDPlain
    {
        public int? randomizedSequenceId { get; set; }
    }

    public class QuestionResponse
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? randomizedSequenceId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public decimal? score { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? interfaceTag { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<unAttemptedTagsDNDBucket>? unAttemptedTagsDNDBucket { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<firstHeaderTags>? firstHeaderTags { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<secondHeaderTags>? secondHeaderTags { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<thirdHeaderTags>? thirdHeaderTags { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<fourthHeaderTags>? fourthHeaderTags { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<incorrectTagsDNDBucket>? incorrectTagsDNDBucket { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<UserUnAttemptedTagsDNDPlain>? unAttemptedTagsDNDPlain { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<UserIncorrectTagsDNDPlain>? incorrectTagsDNDPlain { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public UserSourceTag? sourceTags { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<UserTargetTag>? targetTags { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? answer { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<UserAttemptedChoices>? attemptedChoices { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string[]? randomizedLetters { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<UserAnswer>? answers { get; set; }
    }

    public class Root
    {
        public bool isFinished { get; set; }
        public List<QuestionResponse> questionResponses { get; set; }
    }

    public class SecondHeaderTag
    {
        public int? randomizedSequenceId { get; set; }
    }

    public class SourceTags
    {
        public int? randomizedSequenceId { get; set; }
    }

    public class TargetTag
    {
        public int? randomizedSequenceId { get; set; }
    }

    public class UnAttemptedTagsDNDBucket
    {
        public int? randomizedSequenceId { get; set; }
    }

    public class UnAttemptedTagsDNDPlain
    {
        public int? randomizedSequenceId { get; set; }
    }

    public class incorrectAttempt
    {
        public string? label { get; set; }
        public string? value { get; set; }
    }

}
