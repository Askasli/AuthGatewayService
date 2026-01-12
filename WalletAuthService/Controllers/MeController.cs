
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WalletAuthService.Dtos;

namespace WalletAuthService.Controllers
{
    [ApiController]
    [Route("me")]
    [Authorize]
    public class MeController : ControllerBase
    {
        private readonly IUserAccountStore _userAccountStore;
        private readonly ILogger<MeController> _logger;

        public MeController(IUserAccountStore userAccountStore, ILogger<MeController> logger)
        {
            _userAccountStore = userAccountStore;
            _logger = logger;
        }

        [HttpGet]
        [ProducesResponseType(typeof(MeResponse), 200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> GetProfile(CancellationToken cancellationToken)
        {
            string walletAddress;
            try
            {
                walletAddress = AuthUtils.ExtractUserId(User);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Invalid JWT presented to /me.");
                return Unauthorized(new { message = ex.Message });
            }

            var userAccount = await _userAccountStore.GetUserByIdAsync(walletAddress);
            if (userAccount == null)
            {
                return NotFound(new { message = "User not found." });
            }

            var response = new MeResponse
            {
                WalletAddress = userAccount.WalletAddress,
                CreatedAtUtc = userAccount.CreatedAt,
                LastLoginUtc = userAccount.LastLoginUtc
            };

            return Ok(response);
        }
    }
}
