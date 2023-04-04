namespace EQuiz.Objects
{
    public class AuthDto
    {
        public string? status_code { get; set; }
        public string? message { get; set; }
        public string? accessToken { get; set; }
        public string? refreshToken { get; set; }
        public string? Identifier { get; set; }
    }

    public class StatusMessageDto
    {
        public string? status_code { get; set; }
        public string? message { get; set; }
    }

    public class RegisterDto
    {
        public string? status_code { get; set; }
        public string? identifier { get; set; }
        public string? message { get; set; }
        public string? email { get; set; }
        public string? fullName { get; set; }
        public int? roleId { get; set; }
        public string? password { get; set; }
    }

    public class LoginDto
    {
        public string? email { get; set; }
        public string? password { get; set; }
    }
}
