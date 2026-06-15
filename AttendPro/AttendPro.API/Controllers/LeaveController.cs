using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using AttendPro.API.Data;
using AttendPro.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AttendPro.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class LeaveController : ControllerBase
    {
        private readonly AttendProDbContext _context;

        public LeaveController(AttendProDbContext context)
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

        private string GetCurrentUserRole()
        {
            var roleClaim = User.FindFirst(ClaimTypes.Role);
            return roleClaim?.Value ?? string.Empty;
        }

        [HttpPost("apply")]
        public async Task<IActionResult> ApplyForLeave([FromBody] LeaveRequestDto dto)
        {
            try
            {
                var userId = GetCurrentUserId();

                if (dto.LeaveDate.Date <= DateTime.Today)
                {
                    return BadRequest("Same-day or past-day leave requests are not allowed. Leave must be applied at least 1 day in advance.");
                }

                // Check leave balance
                var user = await _context.Users.FindAsync(userId);
                if (user == null) return NotFound("User not found.");

                if (user.LeaveBalance <= 0)
                {
                    return BadRequest("You do not have any leave balance remaining.");
                }

                // Check if already applied for this date
                var existingLeave = await _context.LeaveRequests
                    .FirstOrDefaultAsync(l => l.UserId == userId && l.LeaveDate.Date == dto.LeaveDate.Date);

                if (existingLeave != null)
                {
                    return BadRequest($"You have already applied for leave on {dto.LeaveDate:yyyy-MM-dd}. Status: {existingLeave.Status}");
                }

                var leave = new LeaveRequest
                {
                    UserId = userId,
                    LeaveDate = dto.LeaveDate.Date,
                    LeaveType = dto.LeaveType,
                    Reason = dto.Reason,
                    Status = LeaveStatus.Pending
                };

                _context.LeaveRequests.Add(leave);
                await _context.SaveChangesAsync();

                return Ok("Leave application submitted successfully and is pending approval.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("my-requests")]
        public async Task<IActionResult> GetMyRequests()
        {
            try
            {
                var userId = GetCurrentUserId();
                var requests = await _context.LeaveRequests
                    .Where(l => l.UserId == userId)
                    .OrderByDescending(l => l.LeaveDate)
                    .Select(l => new LeaveRequestDto
                    {
                        LeaveId = l.LeaveId,
                        UserId = l.UserId,
                        LeaveDate = l.LeaveDate,
                        LeaveType = l.LeaveType,
                        Reason = l.Reason,
                        Status = l.Status,
                        AdminRemarks = l.AdminRemarks
                    })
                    .ToListAsync();

                return Ok(requests);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("pending")]
        public async Task<IActionResult> GetPendingRequests()
        {
            try
            {
                var requests = await _context.LeaveRequests
                    .Include(l => l.User)
                    .Where(l => l.Status == LeaveStatus.Pending)
                    .OrderBy(l => l.LeaveDate)
                    .Select(l => new LeaveRequestDto
                    {
                        LeaveId = l.LeaveId,
                        UserId = l.UserId,
                        EmployeeName = l.User != null ? l.User.Name : "Unknown",
                        EmployeeId = l.User != null ? l.User.EmployeeId : "",
                        Department = l.User != null ? l.User.Department : "",
                        LeaveDate = l.LeaveDate,
                        LeaveType = l.LeaveType,
                        Reason = l.Reason,
                        Status = l.Status,
                        AdminRemarks = l.AdminRemarks
                    })
                    .ToListAsync();

                return Ok(requests);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("respond/{leaveId}")]
        public async Task<IActionResult> RespondToLeave(int leaveId, [FromBody] LeaveResponseRequest dto)
        {
            try
            {
                var leave = await _context.LeaveRequests
                    .Include(l => l.User)
                    .FirstOrDefaultAsync(l => l.LeaveId == leaveId);

                if (leave == null)
                {
                    return NotFound("Leave request not found.");
                }

                if (leave.Status != LeaveStatus.Pending)
                {
                    return BadRequest("This leave request has already been processed.");
                }

                leave.Status = dto.Status;
                leave.AdminRemarks = dto.AdminRemarks;

                if (dto.Status == LeaveStatus.Approved)
                {
                    if (leave.User != null)
                    {
                        // Deduct leave balance
                        leave.User.LeaveBalance = Math.Max(0, leave.User.LeaveBalance - 1);

                        // Mark attendance as On Leave for that day
                        var existingAttendance = await _context.Attendances
                            .FirstOrDefaultAsync(a => a.UserId == leave.UserId && a.Date == leave.LeaveDate);

                        if (existingAttendance == null)
                        {
                            var attendance = new Attendance
                            {
                                UserId = leave.UserId,
                                Date = leave.LeaveDate,
                                AttendanceStatus = "On Leave",
                                WorkingHours = 0
                            };
                            _context.Attendances.Add(attendance);
                        }
                        else
                        {
                            existingAttendance.AttendanceStatus = "On Leave";
                            existingAttendance.WorkingHours = 0;
                            existingAttendance.CheckInTime = null;
                            existingAttendance.CheckOutTime = null;
                        }
                    }
                }

                await _context.SaveChangesAsync();

                return Ok($"Leave request has been {dto.Status.ToString().ToLower()} successfully.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}
