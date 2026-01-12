using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace WalletAuthService
{
    public static class AuthUtils
    {
        public static string ExtractUserId(ClaimsPrincipal user)
        {
            if (user == null || !user.Identity.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("User is not authenticated.");
            }

            var userId = user.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                throw new UnauthorizedAccessException("Invalid token: UserId is missing.");
            }
            return userId;
        }

        public static string ExtractUserIdFromJwt(string jwtToken)
        {
            if (string.IsNullOrEmpty(jwtToken))
                throw new ArgumentException("JWT token string is null or empty.", nameof(jwtToken));

            var handler = new JwtSecurityTokenHandler();
            JwtSecurityToken token;

            try
            {
                token = handler.ReadJwtToken(jwtToken);
            }
            catch (Exception ex)
            {
                throw new UnauthorizedAccessException($"Failed to read JWT token. {ex.Message}");
            }

            var sub = token.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub)?.Value;
            if (string.IsNullOrEmpty(sub))
            {
                throw new UnauthorizedAccessException("Invalid token: userId (sub) claim is missing.");
            }

            return sub;
        }
    }
}
