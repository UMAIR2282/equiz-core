namespace EQuiz.Objects
{
    public class AuthDto
    {
        public string? status_code { get; set; }
        public string? message { get; set; }
        public string? accessToken { get; set; }
        public string? refreshToken { get; set; }
    }
}
