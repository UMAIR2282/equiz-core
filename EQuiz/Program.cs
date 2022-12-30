using EQuiz.BAL.Services;
using EQuiz.DAL.Contracts;
using EQuiz.DAL.Data;
using EQuiz.DAL.Models;
using EQuiz.DAL.Repositories;
using EQuiz.Objects;
using EQuiz.Utility;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
ConfigurationManager configuration = builder.Configuration;

// Add services to the container.


builder.Services.Configure<DatabaseSettings>(
    builder.Configuration.GetSection("EQuizDatabase"));


#region Services Singleton

//User Repositry
builder.Services.AddSingleton<IRepositoryUser<User>, UserRepositry>();
builder.Services.AddSingleton<UserService, UserService>();

//Participant Repositry
builder.Services.AddSingleton<IRepositoryParticipant<Participant>, ParticipantRepositry>();
builder.Services.AddSingleton<ParticipantService, ParticipantService>();

//Refresh Token Repositry
builder.Services.AddSingleton<IRepositoryRefreshToken<RefreshToken>, RefreshTokenRepository>();
builder.Services.AddSingleton<RefreshTokenService, RefreshTokenService>();


//BookRepository : 
builder.Services.AddSingleton<IRepositoryEQuiz<Book>, BookRepository>();
builder.Services.AddSingleton<BooksService, BooksService>();

builder.Services.AddSingleton<JWTValidator, JWTValidator>();

builder.Services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();

#endregion

// For Entity Framework
//builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(configuration.GetConnectionString("ConnStr")));

// For Identity
//builder.Services.AddIdentity<AppUser, IdentityRole>()
//    .AddEntityFrameworkStores<AppDbContext>()
//    .AddDefaultTokenProviders();

#region JWT Auth

// Adding Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
})

// Adding Jwt Bearer
.AddJwtBearer(options =>
{
    options.SaveToken = true;
    options.RequireHttpsMetadata = false;
    options.TokenValidationParameters = new TokenValidationParameters()
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ClockSkew = TimeSpan.Zero,

        ValidAudience = configuration["JWT:ValidAudience"],
        ValidIssuer = configuration["JWT:ValidIssuer"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["JWT:Secret"]))
    };
});

#endregion


builder.Services.AddControllers();

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

var loggerFactory = app.Services.GetService<ILoggerFactory>();
loggerFactory.AddFile(configuration["Logging:LogFilePath"].ToString());

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Authentication & Authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();