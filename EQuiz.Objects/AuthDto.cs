namespace EQuiz.Objects
{
    public class AuthDto
    {
        public string? status_code { get; set; }
        public string? message { get; set; }
        public string? accessToken { get; set; }
        public string? refreshToken { get; set; }
    }

    public class StatusMessageDto
    {
        public string? status_code { get; set; }
        public string? message { get; set; }
    }

    public class RegisterDto
    {
        public string? Status { get; set; }
        public string? Identifier { get; set; }
        public string? Message { get; set; }
    }
}
