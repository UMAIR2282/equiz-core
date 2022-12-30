using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EQuiz.Utility;
using System.Security.Claims;

namespace EQuiz.Controllers
{
    [Authorize(Roles = "Administrator")]
    [ApiController]
    [Route("api/[controller]")]
    public class AdministratorController : ControllerBase
    {
        private static readonly string[] Summaries = new[]
        {
        "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
    };

        private readonly ILogger<AdministratorController> _logger;
        private IHttpContextAccessor _httpContextAccessor;

        private readonly JWTValidator _JWTValidator;

        public AdministratorController(ILogger<AdministratorController> logger, IHttpContextAccessor httpContextAccessor, JWTValidator jWTValidator)
        {
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
            _JWTValidator = jWTValidator;
        }

        [HttpGet(Name = "AdministratorWeatherForecast")]
        public IEnumerable<WeatherForecast> Get()
        {
            var identity = HttpContext.User.Identity as ClaimsIdentity;

            var accessToken = _httpContextAccessor.HttpContext.Request.Headers["Authorization"];

            //JWTValidator jWTValidator = new JWTValidator();

            var sss = _JWTValidator.ValidateToken(accessToken);


            //First get user claims    
            var claims = sss.Claims.ToList();

            //Filter specific claim    
            var userId=claims?.FirstOrDefault(x => x.Type.Equals("Id", StringComparison.OrdinalIgnoreCase))?.Value;

            _logger.LogInformation("Weather forecast Get method called");
            return Enumerable.Range(1, 5).Select(index => new WeatherForecast
            {
                Date = DateTime.Now.AddDays(index),
                TemperatureC = Random.Shared.Next(-20, 55),
                Summary = Summaries[Random.Shared.Next(Summaries.Length)]
            })
            .ToArray();
        }


    }
}