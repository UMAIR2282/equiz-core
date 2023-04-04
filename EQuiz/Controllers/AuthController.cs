using EQuiz.BAL.Services;
using EQuiz.Objects;
using EQuiz.StringHelper;
using EQuiz.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace EQuiz.Controllers
{
    [Route("api")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private IHttpContextAccessor _httpContextAccessor;

        private readonly UserService _userService;
        private readonly RefreshTokenService _refreshTokenService;
        private readonly ILogger<AuthController> _logger;

        private readonly JWTValidator _JWTValidator;

        private readonly ParticipantService _participantService;

        public AuthController(UserService userService, RefreshTokenService refreshTokenService, IConfiguration configuration, IHttpContextAccessor httpContextAccessor, ILogger<AuthController> logger, JWTValidator jWTValidator, ParticipantService participantService)
        {
            _userService = userService;
            _refreshTokenService = refreshTokenService;
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
            _JWTValidator = jWTValidator;
            _participantService = participantService;
        }

        #region CMS Auth Region

        [HttpPost]
        [Route("cms/auth")]
        public async Task<IActionResult> Login([FromBody] LoginDto model)
        {
            try
            {


                var user = await _userService.GetAsyncByEmail(model.email);

                var Password = DataEncryptor.Encrypt(ConfigFile.AuthEncrptionKey, model.password, true);

                if (user != null && await _userService.GetAsyncByEmailPassword(model.email, Password) != null)
                {

                    var roleName = (Roles)user.RoleId;

                    var claims = _JWTValidator.ClaimsToList(user, roleName.ToString());

                    var token = _JWTValidator.CreateToken(claims);
                    var refToken = _JWTValidator.GenerateRefreshToken();

                    _ = int.TryParse(_configuration["JWT:RefreshTokenValidityInDays"], out int refreshTokenValidityInDays);

#pragma warning disable CS8604 // Possible null reference argument.
                    RefreshToken refreshTokenInfo = await _refreshTokenService.GetAsyncByUser(user.Id);
#pragma warning restore CS8604 // Possible null reference argument.

                    if (refreshTokenInfo == null)
                    {
                        refreshTokenInfo = new RefreshToken();
                        refreshTokenInfo.Id = string.Empty;
                    }
                    else
                    {
#pragma warning disable CS8601 // Possible null reference assignment.
                        refreshTokenInfo.ReplacedByToken = refreshTokenInfo.Token;
#pragma warning restore CS8601 // Possible null reference assignment.
                    }

                    refreshTokenInfo.Token = refToken;
                    refreshTokenInfo.Expires = DateTime.UtcNow.AddDays(refreshTokenValidityInDays);
                    refreshTokenInfo.IsExpired = false;
                    refreshTokenInfo.Created = DateTime.UtcNow;
#pragma warning disable CS8601 // Possible null reference assignment.
                    refreshTokenInfo.CreatedByIp = HttpContext?.Connection?.RemoteIpAddress?.ToString();
#pragma warning restore CS8601 // Possible null reference assignment.
                    refreshTokenInfo.Revoked = null;

                    refreshTokenInfo.IsActive = true;
                    refreshTokenInfo.UserId = user.Id;

                    if (!string.IsNullOrEmpty(refreshTokenInfo.Id))
                    {

                        await _refreshTokenService.UpdateAsync(refreshTokenInfo.Id, refreshTokenInfo);
                    }
                    else
                    {
                        await _refreshTokenService.CreateAsync(refreshTokenInfo);
                    }

                    return Ok(new
                        AuthDto
                    {
                        accessToken = new JwtSecurityTokenHandler().WriteToken(token),
                        refreshToken = refToken,
                        status_code = Resources.Resources.CMSAuthSuccessStatusCode
                    });
                }

                Response.StatusCode = (int)HttpStatusCode.Unauthorized;

                return Unauthorized(new
                 AuthDto
                {
                    message = Resources.Resources.CMSAuthFailureMessage,
                    status_code = Resources.Resources.CMSAuthFailureStatusCode
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpPatch]
        [Route("cms/auth/refreshToken")]
        public async Task<IActionResult> MakeRefreshTokenVoid([FromBody] AuthDto model)
        {
            try
            {
                ClaimsPrincipal principal = null;
                bool isValidToken = false;
                var accessToken = _httpContextAccessor.HttpContext.Request.Headers["Authorization"].ToString().Replace("Bearer ", string.Empty);
                try
                {
                    principal = _JWTValidator.GetPrincipalFromExpiredToken(accessToken);

                    var claims = principal.Claims.ToList();

                    var exp = claims?.FirstOrDefault(x => x.Type.Equals("exp", StringComparison.OrdinalIgnoreCase))?.Value;
                    long expTime = !string.IsNullOrWhiteSpace(exp) ? Convert.ToInt64(exp) : 0;

                    var tokenExpiryTime = DateTimeOffset.FromUnixTimeSeconds(expTime);

                    if (tokenExpiryTime > DateTimeOffset.UtcNow)
                    {
                        isValidToken = true;
                    }
                }
                catch (Exception)
                {
                    isValidToken = false;
                    principal = null;
                }
                RefreshToken _refreshToken = new RefreshToken();
                if (principal != null && isValidToken)
                {
                    if (!string.IsNullOrEmpty(model.refreshToken))
                    {
                        _refreshToken = await _refreshTokenService.GetAsyncByToken(model.refreshToken);
                        if (_refreshToken != null && _refreshToken.Token == model.refreshToken && _refreshToken.Expires >= DateTime.Now && _refreshToken.IsExpired == false)
                        {
                            _refreshToken.IsExpired = true;
                            _refreshToken.IsActive = false;
                            _refreshToken.Revoked = DateTime.UtcNow;
                            _refreshToken.RevokedByIp = HttpContext?.Connection?.RemoteIpAddress?.ToString();
                            _refreshToken.Token = null;
                            await _refreshTokenService.UpdateAsync(_refreshToken.Id, _refreshToken);

                            AuthManager.SignOut(new JwtSecurityToken(accessToken));

                            return Ok(new
                            {
                                status_code = Resources.Resources.CMSAuthRefreshTokenPatchValidTokenValidRefreshTokenSuccssStatusCode,
                            });
                        }
                        else
                        {
                            var claims = principal.Claims.ToList();

                            var userId = claims?.FirstOrDefault(x => x.Type.Equals("Id", StringComparison.OrdinalIgnoreCase))?.Value;

                            _refreshToken = await _refreshTokenService.GetAsyncByUser(userId);
                            _refreshToken.IsExpired = true;
                            _refreshToken.IsActive = false;
                            _refreshToken.Revoked = DateTime.UtcNow;
                            _refreshToken.RevokedByIp = HttpContext?.Connection?.RemoteIpAddress?.ToString();
                            _refreshToken.Token = null;
                            await _refreshTokenService.UpdateAsync(_refreshToken.Id, _refreshToken);

                            AuthManager.SignOut(new JwtSecurityToken(accessToken));
                            return Ok(new
                            {
                                status_code = Resources.Resources.CMSAuthRefreshTokenPatchValidTokenInvalidRefreshTokenSuccessStatusCode,
                            });
                        }

                    }
                    else
                    {
                        AuthManager.SignOut(new JwtSecurityToken(accessToken));
                        return Ok(new AuthDto
                        {
                            status_code = Resources.Resources.CMSAuthRefreshTokenPatchValidTokenNoRefreshTokenSuccessStatusCode,
                        });
                    }
                }
                else
                {
                    _refreshToken = await _refreshTokenService.GetAsyncByToken(model.refreshToken);
                    if (_refreshToken != null && _refreshToken.Token == model.refreshToken && _refreshToken.Expires >= DateTime.Now)
                    {
                        _refreshToken.IsExpired = true;
                        _refreshToken.IsActive = false;
                        _refreshToken.Revoked = DateTime.UtcNow;
                        _refreshToken.RevokedByIp = HttpContext?.Connection?.RemoteIpAddress?.ToString();
                        _refreshToken.Token = null;
                        await _refreshTokenService.UpdateAsync(_refreshToken.Id, _refreshToken);

                        _JWTValidator.TokenExpiry();
                        return Ok(new AuthDto
                        {
                            status_code = Resources.Resources.CMSAuthRefreshTokenPatchInvalidTokenValidRefreshTokenSuccessStatusCode,
                        });
                    }
                }
                //_JWTValidator.TokenExpiry();
                return Ok(new AuthDto
                {
                    status_code = Resources.Resources.CMSAuthRefreshTokenPatchFailureStatusCode,
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpPost]
        [Route("cms/auth/refreshToken")]
        public async Task<IActionResult> RegenrateTokenUsingRefreshToken([FromBody] AuthDto model)
        {
            try
            {
                var _refreshToken = await _refreshTokenService.GetAsyncByToken(model.refreshToken);

#pragma warning disable CS8600 // Converting null literal or possible null value to non-nullable type.
#pragma warning disable CS8602 // Dereference of a possibly null reference.
#pragma warning restore CS8602 // Dereference of a possibly null reference.
#pragma warning restore CS8600 // Converting null literal or possible null value to non-nullable type.

                //var user = await _userManager.FindByNameAsync(username);

                if (_refreshToken == null || _refreshToken.Token != model.refreshToken || _refreshToken.Expires <= DateTime.Now || _refreshToken.IsExpired == true)
                {
                    return BadRequest(new
                    {
                        message = Resources.Resources.CMSAuthRefreshTokenPostInvalidTokenMessage,
                        status_code = Resources.Resources.CMSAuthRefreshTokenPostFailureStatusCode
                    });
                }

                var userid = _refreshToken.UserId;
                var user = await _userService.GetAsync(userid);

                var roleName = (Roles)user.RoleId;

                var claims = _JWTValidator.ClaimsToList(user, roleName.ToString());

                var newAccessToken = _JWTValidator.CreateToken(claims);
                var newRefreshToken = _JWTValidator.GenerateRefreshToken();

                _ = int.TryParse(_configuration["JWT:RefreshTokenValidityInDays"], out int refreshTokenValidityInDays);

                _refreshToken.Token = newRefreshToken;
                _refreshToken.Expires = DateTime.UtcNow.AddDays(refreshTokenValidityInDays);
                _refreshToken.IsExpired = false;
                _refreshToken.CreatedByIp = HttpContext?.Connection?.RemoteIpAddress?.ToString();

                await _refreshTokenService.UpdateAsync(_refreshToken.Id, _refreshToken);

                return new ObjectResult(new AuthDto
                {
                    accessToken = new JwtSecurityTokenHandler().WriteToken(newAccessToken),
                    refreshToken = newRefreshToken,
                    status_code = Resources.Resources.CMSAuthRefreshTokenPostSuccessStatusCode,
                });
            }
            catch (Exception ex)
            {
                _logger.LogInformation("HttpPost auth/refreshToken Exception:: " + ex.Message);
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpPost]
        [Route("cms/register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto model)
        {
            try
            {
                User user = new User();
                var userExists = await _userService.GetAsyncByEmail(model.email);
                var Identifier = await IdentifierExists(Helper.RandomString(12));

                if (userExists != null)
                    return StatusCode(StatusCodes.Status500InternalServerError, new Response { Status = "Error", Message = "User already exists!" });

                user.Password = DataEncryptor.Encrypt(ConfigFile.AuthEncrptionKey, model.password, true);
                user.Email = model.email;
                user.Identifier = Identifier;
                user.FullName = model.fullName;
                user.RoleId = model.roleId ?? 1;
                user.CreatedDateTime = DateTime.UtcNow;
                user.UpdatedDateTime = null;
                var result = await _userService.CreateAsync(user);
                if (!result)
                    return StatusCode(StatusCodes.Status500InternalServerError, new Response { Status = "Error", Message = "User creation failed! Please check user details and try again." });

                return Ok(new RegisterDto
                {
                    status_code = Resources.Resources.CMSAuthRegisterSuccessStatusCode,
                    identifier = user.Identifier,
                    email = user.Email
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpGet]
        public async Task<string> IdentifierExists(string Identifier)
        {
            var user = await _userService.GetAsyncByEmail(Identifier);
            if (user != null)
            {
                Identifier = Helper.RandomString(12);
                return await IdentifierExists(Identifier);
            }
            return Identifier;
        }

        #endregion

        #region Frontend Auth Region

        [HttpPost]
        [Route("frontend/auth")]
        public async Task<IActionResult> FrontendLogin([FromBody] AuthDto model)
        {
            try
            {
                //var user = await _userService.GetAsyncByIdentifier(Identifier);
                var user = await _participantService.GetAsyncByIdentifier(model.Identifier);
                if (user != null)
                {
                    var claims = _JWTValidator.ParticipantClaimsToList(user.Identifier, user.Id, "Participant");

                    var token = _JWTValidator.CreateToken(claims);
                    var refToken = _JWTValidator.GenerateRefreshToken();

                    _ = int.TryParse(_configuration["JWT:RefreshTokenValidityInDays"], out int refreshTokenValidityInDays);

                    RefreshToken refreshTokenInfo = await _refreshTokenService.GetAsyncByUser(user.Id);

                    if (refreshTokenInfo == null)
                    {
                        refreshTokenInfo = new RefreshToken();
                        refreshTokenInfo.Id = string.Empty;
                    }
                    else
                    {
                        refreshTokenInfo.ReplacedByToken = refreshTokenInfo.Token;
                    }

                    refreshTokenInfo.Token = refToken;
                    refreshTokenInfo.Expires = DateTime.UtcNow.AddDays(refreshTokenValidityInDays);
                    refreshTokenInfo.IsExpired = false;
                    refreshTokenInfo.Created = DateTime.UtcNow;
                    refreshTokenInfo.CreatedByIp = HttpContext?.Connection?.RemoteIpAddress?.ToString();
                    refreshTokenInfo.Revoked = null;

                    refreshTokenInfo.IsActive = true;
                    refreshTokenInfo.UserId = user.Id;

                    if (!string.IsNullOrEmpty(refreshTokenInfo.Id))
                    {

                        await _refreshTokenService.UpdateAsync(refreshTokenInfo.Id, refreshTokenInfo);
                    }
                    else
                    {
                        await _refreshTokenService.CreateAsync(refreshTokenInfo);
                    }

                    return Ok(new AuthDto
                    {
                        accessToken = new JwtSecurityTokenHandler().WriteToken(token),
                        refreshToken = refToken,
                        status_code = Resources.Resources.FrontendAuthSuccessStatusCode
                    });
                }

                Response.StatusCode = (int)HttpStatusCode.Unauthorized;

                return Unauthorized(new StatusMessageDto
                {
                    message = Resources.Resources.FrontendAuthFailureMessage,
                    status_code = Resources.Resources.FrontendAuthFailureStatusCode
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }

        [HttpPatch]
        [Route("frontend/auth/refreshToken")]
        public async Task<IActionResult> MakeFrontendRefreshTokenVoid([FromBody] AuthDto model)
        {
            try
            {
                ClaimsPrincipal principal = null;
                bool isValidToken = false;
                var accessToken = _httpContextAccessor.HttpContext.Request.Headers["Authorization"].ToString().Replace("Bearer ", string.Empty);
                try
                {
                    principal = _JWTValidator.GetPrincipalFromExpiredToken(accessToken);

                    var claims = principal.Claims.ToList();

                    var exp = claims?.FirstOrDefault(x => x.Type.Equals("exp", StringComparison.OrdinalIgnoreCase))?.Value;
                    long expTime = !string.IsNullOrWhiteSpace(exp) ? Convert.ToInt64(exp) : 0;

                    var tokenExpiryTime = DateTimeOffset.FromUnixTimeSeconds(expTime);

                    if (tokenExpiryTime > DateTimeOffset.UtcNow)
                    {
                        isValidToken = true;
                    }
                }
                catch (Exception)
                {
                    isValidToken = false;
                    principal = null;
                }
                RefreshToken _refreshToken = new RefreshToken();
                if (principal != null && isValidToken)
                {
                    if (!string.IsNullOrEmpty(model.refreshToken))
                    {
                        _refreshToken = await _refreshTokenService.GetAsyncByToken(model.refreshToken);
                        if (_refreshToken != null && _refreshToken.Token == model.refreshToken && _refreshToken.Expires >= DateTime.Now && _refreshToken.IsExpired == false)
                        {
                            _refreshToken.IsExpired = true;
                            _refreshToken.IsActive = false;
                            _refreshToken.Revoked = DateTime.UtcNow;
                            _refreshToken.RevokedByIp = HttpContext?.Connection?.RemoteIpAddress?.ToString();
                            _refreshToken.Token = null;
                            await _refreshTokenService.UpdateAsync(_refreshToken.Id, _refreshToken);

                            AuthManager.SignOut(new JwtSecurityToken(accessToken));

                            return Ok(new
                            {
                                status_code = Resources.Resources.FrontendAuthRefreshTokenPatchValidTokenValidRefreshTokenSuccssStatusCode,
                            });
                        }
                        else
                        {
                            var claims = principal.Claims.ToList();

                            var userId = claims?.FirstOrDefault(x => x.Type.Equals("Id", StringComparison.OrdinalIgnoreCase))?.Value;

                            _refreshToken = await _refreshTokenService.GetAsyncByUser(userId);
                            _refreshToken.IsExpired = true;
                            _refreshToken.IsActive = false;
                            _refreshToken.Revoked = DateTime.UtcNow;
                            _refreshToken.RevokedByIp = HttpContext?.Connection?.RemoteIpAddress?.ToString();
                            _refreshToken.Token = null;
                            await _refreshTokenService.UpdateAsync(_refreshToken.Id, _refreshToken);

                            AuthManager.SignOut(new JwtSecurityToken(accessToken));
                            return Ok(new StatusMessageDto
                            {
                                status_code = Resources.Resources.FrontendAuthRefreshTokenPatchValidTokenInvalidRefreshTokenSuccessStatusCode,
                            });
                        }

                    }
                    else
                    {
                        AuthManager.SignOut(new JwtSecurityToken(accessToken));
                        return Ok(new StatusMessageDto
                        {
                            status_code = Resources.Resources.FrontendAuthRefreshTokenPatchValidTokenNoRefreshTokenSuccessStatusCode,
                        });
                    }
                }
                else
                {
                    _refreshToken = await _refreshTokenService.GetAsyncByToken(model.refreshToken);
                    if (_refreshToken != null && _refreshToken.Token == model.refreshToken && _refreshToken.Expires >= DateTime.Now)
                    {
                        _refreshToken.IsExpired = true;
                        _refreshToken.IsActive = false;
                        _refreshToken.Revoked = DateTime.UtcNow;
                        _refreshToken.RevokedByIp = HttpContext?.Connection?.RemoteIpAddress?.ToString();
                        _refreshToken.Token = null;
                        await _refreshTokenService.UpdateAsync(_refreshToken.Id, _refreshToken);

                        _JWTValidator.TokenExpiry();
                        return Ok(new StatusMessageDto
                        {
                            status_code = Resources.Resources.FrontendAuthRefreshTokenPatchInvalidTokenValidRefreshTokenSuccessStatusCode,
                        });
                    }
                }
                //_JWTValidator.TokenExpiry();
                return Ok(new StatusMessageDto
                {
                    status_code = Resources.Resources.FrontendAuthRefreshTokenPatchFailureStatusCode,
                });
            }
            catch (Exception ex)
            {
                var msg = ex.Message;
                return BadRequest(new StatusMessageDto
                {
                    message = Resources.Resources.GeneralErrorSomethingWentWrong,
                    status_code = Resources.Resources.FrontendAuthRefreshTokenPatchFailureStatusCode
                });
            }
        }

        [HttpPost]
        [Route("frontend/auth/refreshToken")]
        public async Task<IActionResult> RegenrateFrontendTokenUsingRefreshToken([FromBody] AuthDto model)
        {
            try
            {
                var _refreshToken = await _refreshTokenService.GetAsyncByToken(model.refreshToken);

#pragma warning disable CS8600 // Converting null literal or possible null value to non-nullable type.
#pragma warning disable CS8602 // Dereference of a possibly null reference.
#pragma warning restore CS8602 // Dereference of a possibly null reference.
#pragma warning restore CS8600 // Converting null literal or possible null value to non-nullable type.

                //var user = await _userManager.FindByNameAsync(username);

                if (_refreshToken == null || _refreshToken.Token != model.refreshToken || _refreshToken.Expires <= DateTime.Now || _refreshToken.IsExpired == true)
                {
                    return BadRequest(new StatusMessageDto
                    {
                        message = Resources.Resources.FrontendAuthRefreshTokenPostInvalidTokenMessage,
                        status_code = Resources.Resources.FrontendAuthRefreshTokenPostFailureStatusCode
                    });
                }

                var userid = _refreshToken.UserId;
                var user = await _userService.GetAsync(userid);

                var roleName = (Roles)user.RoleId;

                var claims = _JWTValidator.ClaimsToList(user, roleName.ToString());

                var newAccessToken = _JWTValidator.CreateToken(claims);
                var newRefreshToken = _JWTValidator.GenerateRefreshToken();

                _ = int.TryParse(_configuration["JWT:RefreshTokenValidityInDays"], out int refreshTokenValidityInDays);

                _refreshToken.Token = newRefreshToken;
                _refreshToken.Expires = DateTime.UtcNow.AddDays(refreshTokenValidityInDays);
                _refreshToken.IsExpired = false;
                _refreshToken.CreatedByIp = HttpContext?.Connection?.RemoteIpAddress?.ToString();

                await _refreshTokenService.UpdateAsync(_refreshToken.Id, _refreshToken);

                return new ObjectResult(new AuthDto
                {
                    accessToken = new JwtSecurityTokenHandler().WriteToken(newAccessToken),
                    refreshToken = newRefreshToken,
                    status_code = Resources.Resources.FrontendAuthRefreshTokenPostSuccessStatusCode,
                });
            }
            catch (Exception ex)
            {
                _logger.LogInformation("HttpPost auth/refreshToken Exception:: " + ex.Message);
                return StatusCode(StatusCodes.Status500InternalServerError, ex.StackTrace);
            }
        }
        #endregion
    }
}
