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
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Net;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
ConfigurationManager configuration = builder.Configuration;

// Add services to the container.


builder.Services.Configure<DatabaseSettings>(
    builder.Configuration.GetSection("EQuizDatabase"));

ConfigFile.eQuizAPIBase = builder.Configuration.GetValue<string>("ProjConfig:eQuizAPI");
ConfigFile.AudioRootFolder = builder.Configuration.GetValue<string>("ProjConfig:AudioRootFolder");
ConfigFile.ResourcesRootFolder = builder.Configuration.GetValue<string>("ProjConfig:ResourcesRootFolder");
ConfigFile.TestResultsFolder = builder.Configuration.GetValue<string>("ProjConfig:TestResultsFolder");
ConfigFile.AuthEncrptionKey = builder.Configuration.GetValue<string>("ProjConfig:AuthEncrptionKey");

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

//Test Repositry
builder.Services.AddSingleton<IRepositoryTest<Test>, TestRepository>();
builder.Services.AddSingleton<IRepositoryUserTest<UserTest>, UserTestRepository>();
builder.Services.AddSingleton<TestsService, TestsService>();

//QuestionModeRepository : 
builder.Services.AddSingleton<IRepositoryQuestionMode<QuestionMode>, QuestionModeRepository>();
builder.Services.AddSingleton<QuestionModesService, QuestionModesService>();

//QuestionModeRepository : 
builder.Services.AddSingleton<IRepositoryAudioFiles<AudioFiles>, AudioFilesRepository>();
builder.Services.AddSingleton<AudioFilesService, AudioFilesService>();

//ParticipantTestRepositry
builder.Services.AddSingleton<IRepositoryParticipantTest<ParticipantTestViewModal>, ParticipantTestRepositry>();

builder.Services.AddSingleton<JWTValidator, JWTValidator>();

builder.Services.AddSingleton<AudioFilesProcessor, AudioFilesProcessor>();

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
//builder.Services.AddEndpointsApiExplorer();
//builder.Services.AddSwaggerGen();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "EQuiz", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme()
    {
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "JWT Authorization header using the Bearer scheme."
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement{
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    });
});

var app = builder.Build();

var loggerFactory = app.Services.GetService<ILoggerFactory>();
loggerFactory.AddFile(configuration["Logging:LogFilePath"].ToString());

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("QA"))
{
    app.UseSwagger();
    app.UseSwaggerUI();


}

//app.UseStaticFiles(new StaticFileOptions
//{
//    FileProvider = new PhysicalFileProvider(
//           Path.Combine(builder.Environment.ContentRootPath, "wwwroot")),
//    RequestPath = "/staticfiles"
//});
app.UseStaticFiles(new StaticFileOptions()
{
    FileProvider = new PhysicalFileProvider(Path.Combine(Directory.GetCurrentDirectory(), Path.Combine("wwwroot"))),
    RequestPath = new PathString("/clips")
});

// Authentication & Authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();