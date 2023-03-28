namespace EQuiz.Objects
{
    public class AuthDto
    {
        public string? status_code { get; set; }
        public string? message { get; set; }
        public string? accessToken { get; set; }
        public string? refreshToken { get; set; }
        public string? ipAddress { get; set; }
        public string? Identifier { get; set; }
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
        public string? Email { get; set; }
        public string? Password { get; set; }
    }

    public class LoginDto
    {
        public string email { get; set; }
        public string password { get; set; }
        public string? ipAddress { get; set; }
    }
}
