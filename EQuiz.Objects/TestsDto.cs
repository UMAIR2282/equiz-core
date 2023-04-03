namespace EQuiz.Objects
{
    public class TestsDto
    {
        public string? message { get; set; }
        public string? status_code { get; set; }
        public List<TestViewModel>? tests { get; set; }
    }

    public class TestDetailDto
    {
        public Test? test { get; set; }
        public string? status_code { get; set; }
        public string? token { get; set; }
        public string? message { get; set; }
        public int? total { get; set; }

        public DateTime? serverDateTime {get; set;}
    }
}
