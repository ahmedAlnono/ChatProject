// Controllers/AuthController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ChatApi.Services.Interfaces;
using ChatApi.Models.DTOs;
using System.Security.Claims;

namespace ChatApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IUserService _userService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            IAuthService authService,
            IUserService userService,
            ILogger<AuthController> logger)
        {
            _authService = authService;
            _userService = userService;
            _logger = logger;
        }

        /// <summary>
        /// Register a new user account
        /// </summary>
        /// <param name="registerDto">Registration details</param>
        /// <returns>Authentication response with tokens</returns>
        [HttpPost("register")]
        [ProducesResponseType(typeof(AuthResponseDto), 200)]
        [ProducesResponseType(typeof(AuthResponseDto), 400)]
        [ProducesResponseType(500)]
        public async Task<IActionResult> Register([FromBody] RegisterDto registerDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new AuthResponseDto
                    {
                        Success = false,
                        Message = "Invalid registration data",
                        Errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)).ToList()
                    });
                }

                var result = await _authService.RegisterAsync(registerDto);
                
                if (!result.Success)
                {
                    return BadRequest(result);
                }

                _logger.LogInformation("New user registered: {Username}", registerDto.Username);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during registration");
                return StatusCode(500, new AuthResponseDto
                {
                    Success = false,
                    Message = "An error occurred during registration"
                });
            }
        }

        /// <summary>
        /// Login to existing account
        /// </summary>
        /// <param name="loginDto">Login credentials</param>
        /// <returns>Authentication response with tokens</returns>
        [HttpPost("login")]
        [ProducesResponseType(typeof(AuthResponseDto), 200)]
        [ProducesResponseType(typeof(AuthResponseDto), 401)]
        [ProducesResponseType(500)]
        public async Task<IActionResult> Login([FromBody] LoginDto loginDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new AuthResponseDto
                    {
                        Success = false,
                        Message = "Invalid login data"
                    });
                }

                var result = await _authService.LoginAsync(loginDto);
                
                if (!result.Success)
                {
                    return Unauthorized(result);
                }

                // Set refresh token as HTTP-only cookie for additional security
                SetRefreshTokenCookie(result.RefreshToken);
                
                _logger.LogInformation("User logged in: {Username}", result.User?.Username);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login");
                return StatusCode(500, new AuthResponseDto
                {
                    Success = false,
                    Message = "An error occurred during login"
                });
            }
        }

        /// <summary>
        /// Refresh access token using refresh token
        /// </summary>
        /// <returns>New authentication response with fresh tokens</returns>
        [HttpPost("refresh")]
        [ProducesResponseType(typeof(AuthResponseDto), 200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(500)]
        public async Task<IActionResult> RefreshToken()
        {
            try
            {
                // Get refresh token from cookie or request body
                var refreshToken = Request.Cookies["refreshToken"] ?? 
                                  (await GetRefreshTokenFromBody())?.RefreshToken;
                
                if (string.IsNullOrEmpty(refreshToken))
                {
                    return Unauthorized(new AuthResponseDto
                    {
                        Success = false,
                        Message = "Refresh token not provided"
                    });
                }

                var result = await _authService.RefreshTokenAsync(refreshToken);
                
                if (!result.Success)
                {
                    return Unauthorized(result);
                }

                SetRefreshTokenCookie(result.RefreshToken);
                
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refreshing token");
                return StatusCode(500, new AuthResponseDto
                {
                    Success = false,
                    Message = "An error occurred while refreshing token"
                });
            }
        }

        /// <summary>
        /// Logout current user
        /// </summary>
        /// <returns>Logout result</returns>
        [Authorize]
        [HttpPost("logout")]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(500)]
        public async Task<IActionResult> Logout()
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                {
                    return Unauthorized(new { message = "User not authenticated" });
                }

                var result = await _authService.LogoutAsync(userId.Value);
                
                if (result)
                {
                    // Remove refresh token cookie
                    Response.Cookies.Delete("refreshToken");
                    
                    _logger.LogInformation("User {UserId} logged out", userId.Value);
                    return Ok(new { success = true, message = "Logged out successfully" });
                }
                
                return BadRequest(new { success = false, message = "Logout failed" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during logout");
                return StatusCode(500, new { success = false, message = "An error occurred during logout" });
            }
        }

        /// <summary>
        /// Change user password
        /// </summary>
        /// <param name="changePasswordDto">Password change details</param>
        /// <returns>Operation result</returns>
        [Authorize]
        [HttpPost("change-password")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto changePasswordDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new { success = false, message = "Invalid password data" });
                }

                var userId = GetUserId();
                if (!userId.HasValue)
                {
                    return Unauthorized(new { success = false, message = "User not authenticated" });
                }

                var result = await _authService.ChangePasswordAsync(userId.Value, changePasswordDto);
                
                if (result)
                {
                    _logger.LogInformation("Password changed for user {UserId}", userId.Value);
                    return Ok(new { success = true, message = "Password changed successfully" });
                }
                
                return BadRequest(new { success = false, message = "Failed to change password. Check your current password." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing password");
                return StatusCode(500, new { success = false, message = "An error occurred while changing password" });
            }
        }

        /// <summary>
        /// Request password reset (forgot password)
        /// </summary>
        /// <param name="email">User email address</param>
        /// <returns>Operation result</returns>
        [HttpPost("forgot-password")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto forgotPasswordDto)
        {
            try
            {
                if (string.IsNullOrEmpty(forgotPasswordDto.Email))
                {
                    return BadRequest(new { success = false, message = "Email is required" });
                }

                var result = await _authService.ForgotPasswordAsync(forgotPasswordDto.Email);
                
                // Always return success even if email doesn't exist (security best practice)
                return Ok(new { 
                    success = true, 
                    message = "If your email is registered, you will receive a password reset link" 
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in forgot password for email {Email}", forgotPasswordDto.Email);
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Reset password using token
        /// </summary>
        /// <param name="resetPasswordDto">Reset password details with token</param>
        /// <returns>Operation result</returns>
        [HttpPost("reset-password")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto resetPasswordDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new { success = false, message = "Invalid reset data" });
                }

                var result = await _authService.ResetPasswordAsync(resetPasswordDto);
                
                if (result)
                {
                    _logger.LogInformation("Password reset for email {Email}", resetPasswordDto.Email);
                    return Ok(new { success = true, message = "Password reset successfully" });
                }
                
                return BadRequest(new { success = false, message = "Invalid or expired reset token" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resetting password");
                return StatusCode(500, new { success = false, message = "An error occurred while resetting password" });
            }
        }

        /// <summary>
        /// Verify email address with verification code
        /// </summary>
        /// <param name="verifyEmailDto">Email verification details</param>
        /// <returns>Operation result</returns>
        [HttpPost("verify-email")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailDto verifyEmailDto)
        {
            try
            {
                if (string.IsNullOrEmpty(verifyEmailDto.Email) || string.IsNullOrEmpty(verifyEmailDto.VerificationCode))
                {
                    return BadRequest(new { success = false, message = "Email and verification code are required" });
                }

                var result = await _authService.VerifyEmailAsync(verifyEmailDto.Email, verifyEmailDto.VerificationCode);
                
                if (result)
                {
                    _logger.LogInformation("Email verified for {Email}", verifyEmailDto.Email);
                    return Ok(new { success = true, message = "Email verified successfully" });
                }
                
                return BadRequest(new { success = false, message = "Invalid verification code" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying email");
                return StatusCode(500, new { success = false, message = "An error occurred while verifying email" });
            }
        }

        /// <summary>
        /// Resend email verification code
        /// </summary>
        /// <param name="email">User email address</param>
        /// <returns>Operation result</returns>
        [HttpPost("resend-verification")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> ResendVerification([FromBody] ResendVerificationDto resendVerificationDto)
        {
            try
            {
                if (string.IsNullOrEmpty(resendVerificationDto.Email))
                {
                    return BadRequest(new { success = false, message = "Email is required" });
                }

                // This would generate and send a new verification code
                // await _authService.ResendVerificationCodeAsync(resendVerificationDto.Email);
                
                return Ok(new { 
                    success = true, 
                    message = "Verification code has been sent to your email" 
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resending verification code");
                return StatusCode(500, new { success = false, message = "An error occurred while sending verification code" });
            }
        }

        /// <summary>
        /// Validate email uniqueness (for registration forms)
        /// </summary>
        /// <param name="email">Email to check</param>
        /// <returns>Email availability</returns>
        [HttpGet("check-email")]
        [ProducesResponseType(200)]
        public async Task<IActionResult> CheckEmailAvailability([FromQuery] string email)
        {
            try
            {
                if (string.IsNullOrEmpty(email))
                {
                    return BadRequest(new { success = false, message = "Email is required" });
                }

                var isUnique = await _authService.IsEmailUniqueAsync(email);
                return Ok(new { 
                    success = true, 
                    isAvailable = isUnique,
                    message = isUnique ? "Email is available" : "Email is already registered"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking email availability");
                return StatusCode(500, new { success = false, message = "An error occurred while checking email" });
            }
        }

        /// <summary>
        /// Validate username uniqueness (for registration forms)
        /// </summary>
        /// <param name="username">Username to check</param>
        /// <returns>Username availability</returns>
        [HttpGet("check-username")]
        [ProducesResponseType(200)]
        public async Task<IActionResult> CheckUsernameAvailability([FromQuery] string username)
        {
            try
            {
                if (string.IsNullOrEmpty(username))
                {
                    return BadRequest(new { success = false, message = "Username is required" });
                }

                var isUnique = await _authService.IsUsernameUniqueAsync(username);
                return Ok(new { 
                    success = true, 
                    isAvailable = isUnique,
                    message = isUnique ? "Username is available" : "Username is already taken"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking username availability");
                return StatusCode(500, new { success = false, message = "An error occurred while checking username" });
            }
        }

        /// <summary>
        /// Get current authenticated user information
        /// </summary>
        /// <returns>Current user details</returns>
        [Authorize]
        [HttpGet("me")]
        [ProducesResponseType(typeof(UserDto), 200)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> GetCurrentUser()
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                {
                    return Unauthorized(new { success = false, message = "User not authenticated" });
                }

                var user = await _userService.GetUserByIdAsync(userId.Value);
                
                if (user == null)
                {
                    return NotFound(new { success = false, message = "User not found" });
                }

                return Ok(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current user");
                return StatusCode(500, new { success = false, message = "An error occurred while fetching user data" });
            }
        }

        /// <summary>
        /// Revoke all refresh tokens for current user
        /// </summary>
        /// <returns>Operation result</returns>
        [Authorize]
        [HttpPost("revoke-tokens")]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> RevokeAllTokens()
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                {
                    return Unauthorized(new { success = false, message = "User not authenticated" });
                }

                await _authService.RevokeAllUserTokensAsync(userId.Value);
                
                // Remove refresh token cookie
                Response.Cookies.Delete("refreshToken");
                
                _logger.LogInformation("All tokens revoked for user {UserId}", userId.Value);
                return Ok(new { success = true, message = "All tokens have been revoked" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error revoking tokens");
                return StatusCode(500, new { success = false, message = "An error occurred while revoking tokens" });
            }
        }

        #region Helper Methods

        private int? GetUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out int userId))
                return userId;
            return null;
        }

        private void SetRefreshTokenCookie(string refreshToken)
        {
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = DateTime.UtcNow.AddDays(7),
                Path = "/"
            };
            
            Response.Cookies.Append("refreshToken", refreshToken, cookieOptions);
        }

        private async Task<RefreshTokenRequest?> GetRefreshTokenFromBody()
        {
            try
            {
                // Read request body to get refresh token
                Request.EnableBuffering();
                var body = await new StreamReader(Request.Body).ReadToEndAsync();
                Request.Body.Position = 0;
                
                if (!string.IsNullOrEmpty(body))
                {
                    var json = System.Text.Json.JsonSerializer.Deserialize<RefreshTokenRequest>(body);
                    return json;
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Failed to read refresh token from body");
            }
            
            return null;
        }

        #endregion
    }

    #region Additional DTOs

    public class ForgotPasswordDto
    {
        public string Email { get; set; } = string.Empty;
    }

    public class VerifyEmailDto
    {
        public string Email { get; set; } = string.Empty;
        public string VerificationCode { get; set; } = string.Empty;
    }

    public class ResendVerificationDto
    {
        public string Email { get; set; } = string.Empty;
    }

    public class RefreshTokenRequest
    {
        public string RefreshToken { get; set; } = string.Empty;
    }

    #endregion
}