
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WalletAuthService.Dtos;

namespace WalletAuthService.Controllers
{
    [ApiController]
    [Route("auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly ILogger<AuthController> _logger;
        private readonly IConfiguration _configuration;

        public AuthController(IAuthService authService, ILogger<AuthController> logger, IConfiguration configuration)
        {
            _authService = authService;
            _logger = logger;
            _configuration = configuration;
        }

        [HttpPost("challenge")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ChallengeResponse), 200)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> CreateChallenge([FromBody] ChallengeRequest request, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var ttlSeconds = _configuration.GetValue<int?>("Auth:ChallengeTtlSeconds") ?? 120;
            var ttl = TimeSpan.FromSeconds(ttlSeconds);
            var response = await _authService.CreateChallengeAsync(request.WalletAddress, ttl, cancellationToken);
            return Ok(response);
        }

        [HttpPost("login")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(AuthTokensResponse), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(404)]
        [ProducesResponseType(409)]
        public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var tokens = await _authService.AuthenticateUserAsync(
                    request.WalletAddress,
                    request.ChallengeId,
                    request.SignatureBase64,
                    cancellationToken);

                return Ok(tokens);
            }
            catch (ChallengeValidationException ex) when (ex.Status == ChallengeUseStatus.NotFound)
            {
                return NotFound(new { message = "Challenge not found." });
            }
            catch (ChallengeValidationException ex) when (ex.Status == ChallengeUseStatus.AlreadyUsed)
            {
                return Conflict(new { message = "Challenge already used." });
            }
            catch (ChallengeValidationException ex) when (ex.Status == ChallengeUseStatus.Expired)
            {
                return Unauthorized(new { message = "Challenge expired." });
            }
            catch (ChallengeValidationException ex) when (ex.Status == ChallengeUseStatus.WalletMismatch)
            {
                return Unauthorized(new { message = "Challenge wallet mismatch." });
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Login failed for wallet {WalletAddress}.", request.WalletAddress);
                return Unauthorized(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Login failed for wallet {WalletAddress}.", request.WalletAddress);
                return StatusCode(500, new { message = "Internal server error." });
            }
        }

        [HttpPost("refresh")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(AuthTokensResponse), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var tokens = await _authService.RefreshTokensAsync(request.WalletAddress, request.RefreshToken, cancellationToken);
                return Ok(tokens);
            }
            catch (UserNotFoundException)
            {
                return NotFound(new { message = "User not found." });
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Refresh failed for wallet {WalletAddress}.", request.WalletAddress);
                return Unauthorized(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Refresh failed for wallet {WalletAddress}.", request.WalletAddress);
                return StatusCode(500, new { message = "Internal server error." });
            }
        }
    }
}
