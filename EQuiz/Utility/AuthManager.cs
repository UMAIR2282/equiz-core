using EQuiz.BAL.Services;
using EQuiz.Controllers;
using EQuiz.Objects;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Microsoft.IdentityModel.Tokens;
using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace EQuiz.Utility
{
    public class AuthManager
    {
        private static readonly ConcurrentDictionary<string, DateTime> DisavowedSignatures = new();

        public IConfiguration _configuration;

        public AuthManager(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public bool ValidateTokenLifetime(DateTime? notBefore,
                                           DateTime? expires,
                                           SecurityToken securityToken,
                                           TokenValidationParameters validationParameters) =>
           securityToken is JwtSecurityToken token &&
           token.ValidFrom <= DateTime.UtcNow &&
           token.ValidTo >= DateTime.UtcNow &&
           DisavowedSignatures.ContainsKey(token.RawSignature) is false;

        public static void SignOut(SecurityToken securityToken)
        {
            if (securityToken is JwtSecurityToken token)
                DisavowedSignatures.TryAdd(token.RawSignature, token.ValidTo);

            foreach ((string? key, DateTime _) in DisavowedSignatures.Where(x => x.Value < DateTime.UtcNow))
                DisavowedSignatures.TryRemove(key, out DateTime _);
        }


    }


}
