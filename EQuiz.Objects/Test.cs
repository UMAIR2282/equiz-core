using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json.Serialization;

namespace EQuiz.Objects
{
    // Root myDeserializedClass = JsonConvert.DeserializeObject<Root>(myJsonResponse);

    [BsonCollection("Tests")]
    public class Test
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }
        public string? name { get; set; }
        public string? token { get; set; }
        public DateTime? lastModifiedDate { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        [BsonElement("UserId")]
        public string? UserId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public AdditionalDetails? additionalDetails { get; set; }

        //[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<Question>? questions { get; set; }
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
        public DateTime dateTime { get; set; }
    }

    public class Timer
    {
        public bool isEnabled { get; set; }
        public int minutes { get; set; }
        public int seconds { get; set; }
    }

    public class Question
    {
        public string? Id { get; set; }
        public string? promptEn { get; set; }
        public string? promptJa { get; set; }
        public bool isRequired { get; set; }
        public int score { get; set; }
        public string? interfaceTag { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public WordItem? wordItem { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public WordItems? wordItems { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<Pair>? pairs { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SourceItem? sourceItem { get; set; }
        
        public int sartingPos { get; set; }
        public int endingPos { get; set; }
        public bool isHideTheRest { get; set; }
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
        public string? firstAudioClip { get; set; }
        public string? firstName { get; set; }
        public string? firstFileName { get; set; }
        public string? firstUrl { get; set; }
        public string? secondAudioClip { get; set; }
        public string? secondName { get; set; }
        public string? secondFileName { get; set; }
        public string? secondUrl { get; set; }
        public bool isRhymed { get; set; }
    }

    public class WordItem
    {
        public string? audioClip { get; set; }
        public string? name { get; set; }
        public string? fileName { get; set; }
        public string? url { get; set; }
    }

    public class WordItems
    {
        //[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? audioClip { get; set; }
        //[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? name { get; set; }
        //[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? fileName { get; set; }
        public string? url { get; set; }
    }

    public class SourceItem
    {
        public string? audioClip { get; set; }
        public string? fileName { get; set; }
        public string? name { get; set; }
        public string? url { get; set; }
    }

    public class TargetItem
    {
        public string? audioClip { get; set; }
        public string? fileName { get; set; }
        public string? name { get; set; }
        public string? url { get; set; }
    }

    public class FirstHeader
    {
        public string? audioClip { get; set; }
        public string? name { get; set; }
        public string? fileName { get; set; }
        public string? url { get; set; }
    }

    public class FirstHeaderItem
    {
        public string? audioClip { get; set; }
        public string? name { get; set; }
        public string? fileName { get; set; }
        public string? url { get; set; }
    }

    public class FourthHeader
    {
        public string? audioClip { get; set; }
        public string? name { get; set; }
        public string? fileName { get; set; }
        public string? url { get; set; }
    }

    public class FourthHeaderItem
    {
        public string? audioClip { get; set; }
        public string? name { get; set; }
        public string? fileName { get; set; }
        public string? url { get; set; }
    }

    public class IncorrectHeaderItem
    {
        public string? audioClip { get; set; }
        public string? name { get; set; }
        public string? fileName { get; set; }
        public string? url { get; set; }
    }

    public class SecondHeader
    {
        public string? audioClip { get; set; }
        public string? name { get; set; }
        public string? fileName { get; set; }
        public string? url { get; set; }
    }

    public class SecondHeaderItem
    {
        public string? audioClip { get; set; }
        public string? name { get; set; }
        public string? fileName { get; set; }
        public string? url { get; set; }
    }

    public class ThirdHeader
    {
        public string? audioClip { get; set; }
        public string? name { get; set; }
        public string? fileName { get; set; }
        public string? url { get; set; }
    }

    public class ThirdHeaderItem
    {
        public string? audioClip { get; set; }
        public string? name { get; set; }
        public string? fileName { get; set; }
        public string? url { get; set; }
    }

    public class TestViewModel
    {
        public string? name { get; set; }
        public string? oldname { get; set; }
        public string? token { get; set; }
        public string? oldtoken { get; set; }
        public DateTime? lastModifiedDate { get; set; }
    }

    public class TestClassProps
    {
        public string Name { get; set; }
        public string YearStr { get; set; }
        public string ClassStr { get; set; }
        public string BlockStr { get; set; }
    }
}
