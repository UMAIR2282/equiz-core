using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EQuiz.Objects
{
    // Root myDeserializedClass = JsonConvert.DeserializeObject<Root>(myJsonResponse);
    
    public class Test
    {
        public string name { get; set; }
        public string token { get; set; }
        public AdditionalDetails? additionalDetails { get; set; }
        public List<Question>? questions { get; set; }
    }

    public class AdditionalDetails
    {
        public Timer? timer { get; set; }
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
        public string promptEn { get; set; }
        public string promptJa { get; set; }
        public bool isRequired { get; set; }
        public int score { get; set; }
        public string interfaceTag { get; set; }
        public WordItem? wordItem { get; set; }
        public WordItems? wordItems { get; set; }
        public List<Pair>? pairs { get; set; }
        public SourceItem? sourceItem { get; set; }
        public int sartingPos { get; set; }
        public int endingPos { get; set; }
        public bool isHideTheRest { get; set; }
        public List<TargetItem>? targetItems { get; set; }
        public FirstHeader? firstHeader { get; set; }
        public SecondHeader? secondHeader { get; set; }
        public ThirdHeader? thirdHeader { get; set; }
        public FourthHeader? fourthHeader { get; set; }
        public List<FirstHeaderItem>? firstHeaderItems { get; set; }
        public List<SecondHeaderItem>? secondHeaderItems { get; set; }
        public List<ThirdHeaderItem>? thirdHeaderItems { get; set; }
        public List<FourthHeaderItem>? fourthHeaderItems { get; set; }
        public List<IncorrectHeaderItem>? incorrectHeaderItems { get; set; }
    }

    public class Pair
    {
        public string firstAudioClip { get; set; }
        public string firstName { get; set; }
        public string firstFileName { get; set; }
        public string secondAudioClip { get; set; }
        public string secondName { get; set; }
        public string secondFileName { get; set; }
        public bool isRhymed { get; set; }
    }

    public class WordItem
    {
        public string audioClip { get; set; }
        public string name { get; set; }
        public string fileName { get; set; }
    }

    public class WordItems
    {
        public string audioClip { get; set; }
        public string name { get; set; }
        public string fileName { get; set; }
    }

    public class SourceItem
    {
        public string audioClip { get; set; }
        public string fileName { get; set; }
        public string name { get; set; }
    }

    public class TargetItem
    {
        public string audioClip { get; set; }
        public string fileName { get; set; }
        public string name { get; set; }
    }

    public class FirstHeader
    {
        public string audioClip { get; set; }
        public string name { get; set; }
        public string fileName { get; set; }
    }

    public class FirstHeaderItem
    {
        public string audioClip { get; set; }
        public string name { get; set; }
        public string fileName { get; set; }
    }

    public class FourthHeader
    {
        public string audioClip { get; set; }
        public string name { get; set; }
        public string fileName { get; set; }
    }

    public class FourthHeaderItem
    {
        public string audioClip { get; set; }
        public string name { get; set; }
        public string fileName { get; set; }
    }

    public class IncorrectHeaderItem
    {
        public string audioClip { get; set; }
        public string name { get; set; }
        public string fileName { get; set; }
    }

    public class SecondHeader
    {
        public string audioClip { get; set; }
        public string name { get; set; }
        public string fileName { get; set; }
    }

    public class SecondHeaderItem
    {
        public string audioClip { get; set; }
        public string name { get; set; }
        public string fileName { get; set; }
    }

    public class ThirdHeader
    {
        public string audioClip { get; set; }
        public string name { get; set; }
        public string fileName { get; set; }
    }

    public class ThirdHeaderItem
    {
        public string audioClip { get; set; }
        public string name { get; set; }
        public string fileName { get; set; }
    }
}
