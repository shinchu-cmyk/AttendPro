using System;
using System.Security.Claims;
using System.Threading.Tasks;
using AttendPro.API.Data;
using AttendPro.API.Utilities;
using AttendPro.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AttendPro.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ProfileController : ControllerBase
    {
        private readonly AttendProDbContext _context;

        public ProfileController(AttendProDbContext context)
        {
            _context = context;
        }

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                throw new UnauthorizedAccessException("User is not authenticated.");
            }
            return userId;
        }

        [HttpGet]
        public async Task<IActionResult> GetProfile()
        {
            try
            {
                var userId = GetCurrentUserId();
                var user = await _context.Users.FindAsync(userId);
                if (user == null) return NotFound("User not found.");

                return Ok(new UserDto
                {
                    UserId = user.UserId,
                    EmployeeId = user.EmployeeId,
                    Name = user.Name,
                    Email = user.Email,
                    Department = user.Department,
                    Role = user.Role,
                    Status = user.Status,
                    LeaveBalance = user.LeaveBalance,
                    Phone = user.Phone,
                    Address = user.Address,
                    ProfilePicture = user.ProfilePicture
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPut]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
        {
            try
            {
                var userId = GetCurrentUserId();
                var user = await _context.Users.FindAsync(userId);
                if (user == null) return NotFound("User not found.");

                if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Email))
                {
                    return BadRequest("Name and Email are required.");
                }

                // Check email unique index
                if (user.Email != request.Email && await _context.Users.AnyAsync(u => u.Email == request.Email))
                {
                    return BadRequest("Email address is already in use by another user.");
                }

                user.Name = request.Name;
                user.Email = request.Email;
                user.Phone = request.Phone;
                user.Address = request.Address;
                
                if (!string.IsNullOrEmpty(request.ProfilePicture))
                {
                    user.ProfilePicture = request.ProfilePicture;
                }

                await _context.SaveChangesAsync();

                return Ok("Profile updated successfully.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPut("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
        {
            try
            {
                var userId = GetCurrentUserId();
                var user = await _context.Users.FindAsync(userId);
                if (user == null) return NotFound("User not found.");

                if (string.IsNullOrWhiteSpace(request.OldPassword) || string.IsNullOrWhiteSpace(request.NewPassword))
                {
                    return BadRequest("Old password and new password are required.");
                }

                if (!PasswordHasher.VerifyPassword(request.OldPassword, user.PasswordHash))
                {
                    return BadRequest("Invalid old password.");
                }

                user.PasswordHash = PasswordHasher.HashPassword(request.NewPassword);
                await _context.SaveChangesAsync();

                return Ok("Password changed successfully.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}
