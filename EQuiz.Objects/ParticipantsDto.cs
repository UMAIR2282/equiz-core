namespace EQuiz.Objects
{
    public class ParticipantsDto
    {
        public string? status_code { get; set; }
        public string? users { get; set; }
        public int? total { get; set; }

        public string? existing_users { get; set; }
        public int? existing_total { get; set; }
    }
    public class CreateParticipantDto
    {
        public string? identifier { get; set; }
    }
}
