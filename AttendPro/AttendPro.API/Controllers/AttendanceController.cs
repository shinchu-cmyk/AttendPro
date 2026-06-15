using System;
using System.Collections.Generic;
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
    public class AttendanceController : ControllerBase
    {
        private readonly AttendProDbContext _context;

        public AttendanceController(AttendProDbContext context)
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

        [HttpPost("check-in")]
        public async Task<IActionResult> CheckIn()
        {
            try
            {
                var userId = GetCurrentUserId();
                var today = DateTime.Today;

                // Check if user already checked in today
                var existingAttendance = await _context.Attendances
                    .FirstOrDefaultAsync(a => a.UserId == userId && a.Date == today);

                if (existingAttendance != null)
                {
                    return BadRequest("You have already checked in for today.");
                }

                var now = DateTime.Now;
                var officeStartTime = today.AddHours(9); // 09:00 AM
                bool isLate = now.TimeOfDay > officeStartTime.TimeOfDay;

                var newAttendance = new Attendance
                {
                    UserId = userId,
                    Date = today,
                    CheckInTime = now,
                    AttendanceStatus = isLate ? "Late" : "Present",
                    IsLateEntry = isLate
                };

                _context.Attendances.Add(newAttendance);

                if (isLate)
                {
                    var lateEntry = new LateEntry
                    {
                        UserId = userId,
                        Date = today,
                        EntryTime = now
                    };
                    _context.LateEntries.Add(lateEntry);
                }

                await _context.SaveChangesAsync();

                return Ok(new { Message = "Check-in successful!", CheckInTime = now, IsLate = isLate });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPost("check-out")]
        public async Task<IActionResult> CheckOut([FromQuery] string remark = "")
        {
            try
            {
                var userId = GetCurrentUserId();
                var today = DateTime.Today;

                var attendance = await _context.Attendances
                    .Include(a => a.Breaks)
                    .FirstOrDefaultAsync(a => a.UserId == userId && a.Date == today);

                if (attendance == null)
                {
                    return BadRequest("You must check in before checking out.");
                }

                if (attendance.CheckOutTime != null)
                {
                    return BadRequest("You have already checked out for today.");
                }

                // If currently on break, end it
                var activeBreak = attendance.Breaks.FirstOrDefault(b => b.BreakEndTime == null);
                if (activeBreak != null)
                {
                    activeBreak.BreakEndTime = DateTime.Now;
                    activeBreak.DurationMinutes = (activeBreak.BreakEndTime.Value - activeBreak.BreakStartTime).TotalMinutes;
                }

                var now = DateTime.Now;
                var officeEndTime = today.AddHours(17); // 05:00 PM (17:00)
                bool isEarly = now.TimeOfDay < officeEndTime.TimeOfDay;

                attendance.CheckOutTime = now;
                attendance.IsEarlyExit = isEarly;

                // Calculate total break duration in hours
                double totalBreakHours = attendance.Breaks.Sum(b => b.DurationMinutes) / 60.0;
                // Calculate elapsed hours between CheckIn and CheckOut
                double elapsedHours = (now - attendance.CheckInTime!.Value).TotalHours;
                // Total working hours
                attendance.WorkingHours = Math.Max(0, Math.Round(elapsedHours - totalBreakHours, 2));

                if (attendance.AttendanceStatus == "Present" && isEarly)
                {
                    // Update status if it was present
                    attendance.AttendanceStatus = "Early Exit";
                }

                if (isEarly)
                {
                    var earlyExit = new EarlyExit
                    {
                        UserId = userId,
                        Date = today,
                        ExitTime = now,
                        Remark = string.IsNullOrWhiteSpace(remark) ? "Early checkout" : remark
                    };
                    _context.EarlyExits.Add(earlyExit);
                }

                await _context.SaveChangesAsync();

                return Ok(new { Message = "Check-out successful!", CheckOutTime = now, WorkingHours = attendance.WorkingHours, IsEarly = isEarly });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPost("break/start")]
        public async Task<IActionResult> StartBreak()
        {
            try
            {
                var userId = GetCurrentUserId();
                var today = DateTime.Today;

                var attendance = await _context.Attendances
                    .Include(a => a.Breaks)
                    .FirstOrDefaultAsync(a => a.UserId == userId && a.Date == today);

                if (attendance == null)
                {
                    return BadRequest("You must check in before starting a break.");
                }

                if (attendance.CheckOutTime != null)
                {
                    return BadRequest("You have already checked out for today.");
                }

                // Check if already on break
                if (attendance.Breaks.Any(b => b.BreakEndTime == null))
                {
                    return BadRequest("You are already on a break.");
                }

                var now = DateTime.Now;
                var newBreak = new Break
                {
                    AttendanceId = attendance.AttendanceId,
                    BreakStartTime = now
                };

                _context.Breaks.Add(newBreak);
                await _context.SaveChangesAsync();

                return Ok(new { Message = "Break started successfully.", StartTime = now });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPost("break/end")]
        public async Task<IActionResult> EndBreak()
        {
            try
            {
                var userId = GetCurrentUserId();
                var today = DateTime.Today;

                var attendance = await _context.Attendances
                    .Include(a => a.Breaks)
                    .FirstOrDefaultAsync(a => a.UserId == userId && a.Date == today);

                if (attendance == null)
                {
                    return BadRequest("No attendance record found for today.");
                }

                var activeBreak = attendance.Breaks.FirstOrDefault(b => b.BreakEndTime == null);
                if (activeBreak == null)
                {
                    return BadRequest("You are not currently on a break.");
                }

                var now = DateTime.Now;
                activeBreak.BreakEndTime = now;
                activeBreak.DurationMinutes = Math.Round((now - activeBreak.BreakStartTime).TotalMinutes, 2);

                await _context.SaveChangesAsync();

                return Ok(new { Message = "Break ended successfully.", EndTime = now, Duration = activeBreak.DurationMinutes });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("today-status")]
        public async Task<IActionResult> GetTodayStatus()
        {
            try
            {
                var userId = GetCurrentUserId();
                var today = DateTime.Today;

                var attendance = await _context.Attendances
                    .Include(a => a.Breaks)
                    .FirstOrDefaultAsync(a => a.UserId == userId && a.Date == today);

                if (attendance == null)
                {
                    return Ok(new EmployeeDashboardStatsDto
                    {
                        TodayStatus = "Not Checked In",
                        OnBreak = false,
                        BreakStatus = "No Break"
                    });
                }

                string todayStatus = "Checked In";
                if (attendance.CheckOutTime != null)
                {
                    todayStatus = "Checked Out";
                }

                var activeBreak = attendance.Breaks.FirstOrDefault(b => b.BreakEndTime == null);
                bool onBreak = activeBreak != null;
                string breakStatus = onBreak ? "On Break" : (attendance.Breaks.Any() ? "Break Finished" : "No Break");

                double totalBreakMinutes = attendance.Breaks
                    .Where(b => b.BreakEndTime != null)
                    .Sum(b => b.DurationMinutes);

                if (onBreak)
                {
                    totalBreakMinutes += (DateTime.Now - activeBreak!.BreakStartTime).TotalMinutes;
                }

                double workingHoursSoFar = 0;
                if (attendance.CheckInTime != null)
                {
                    var endTime = attendance.CheckOutTime ?? DateTime.Now;
                    workingHoursSoFar = (endTime - attendance.CheckInTime.Value).TotalHours - (totalBreakMinutes / 60.0);
                    workingHoursSoFar = Math.Max(0, Math.Round(workingHoursSoFar, 2));
                }

                return Ok(new EmployeeDashboardStatsDto
                {
                    TodayStatus = todayStatus,
                    CheckInTime = attendance.CheckInTime,
                    CheckOutTime = attendance.CheckOutTime,
                    OnBreak = onBreak,
                    BreakStatus = breakStatus,
                    TotalBreakMinutes = Math.Round(totalBreakMinutes, 2),
                    WorkingHoursThisWeek = workingHoursSoFar // Will override with week stats in dashboard endpoints
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("history")]
        public async Task<IActionResult> GetHistory()
        {
            try
            {
                var userId = GetCurrentUserId();
                var history = await _context.Attendances
                    .Include(a => a.Breaks)
                    .Where(a => a.UserId == userId)
                    .OrderByDescending(a => a.Date)
                    .Select(a => new AttendanceDto
                    {
                        AttendanceId = a.AttendanceId,
                        UserId = a.UserId,
                        Date = a.Date,
                        CheckInTime = a.CheckInTime,
                        CheckOutTime = a.CheckOutTime,
                        WorkingHours = a.WorkingHours,
                        AttendanceStatus = a.AttendanceStatus,
                        IsLateEntry = a.IsLateEntry,
                        IsEarlyExit = a.IsEarlyExit,
                        Breaks = a.Breaks.Select(b => new BreakDto
                        {
                            BreakId = b.BreakId,
                            AttendanceId = b.AttendanceId,
                            BreakStartTime = b.BreakStartTime,
                            BreakEndTime = b.BreakEndTime,
                            DurationMinutes = b.DurationMinutes
                        }).ToList()
                    })
                    .ToListAsync();

                return Ok(history);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("analytics")]
        public async Task<IActionResult> GetAnalytics()
        {
            try
            {
                var userId = GetCurrentUserId();
                var user = await _context.Users.FindAsync(userId);
                if (user == null) return NotFound("User not found.");

                var today = DateTime.Today;
                var startOfWeek = today.AddDays(-(int)today.DayOfWeek + (int)DayOfWeek.Monday);
                var startOfMonth = new DateTime(today.Year, today.Month, 1);

                var allAttendances = await _context.Attendances
                    .Where(a => a.UserId == userId)
                    .ToListAsync();

                var monthAttendances = allAttendances.Where(a => a.Date >= startOfMonth).ToList();
                var weekAttendances = allAttendances.Where(a => a.Date >= startOfWeek).ToList();

                // Compute attendance rate
                int presentDays = allAttendances.Count(a => a.AttendanceStatus == "Present" || a.AttendanceStatus == "Late" || a.AttendanceStatus == "Early Exit");
                int totalTrackedDays = allAttendances.Count;
                double attendancePercentage = totalTrackedDays > 0 ? (double)presentDays / totalTrackedDays * 100.0 : 100.0;

                double hoursThisWeek = weekAttendances.Sum(a => a.WorkingHours);

                var recentHistory = allAttendances
                    .OrderByDescending(a => a.Date)
                    .Take(7)
                    .Select(a => new AttendanceDto
                    {
                        AttendanceId = a.AttendanceId,
                        Date = a.Date,
                        CheckInTime = a.CheckInTime,
                        CheckOutTime = a.CheckOutTime,
                        WorkingHours = a.WorkingHours,
                        AttendanceStatus = a.AttendanceStatus,
                        IsLateEntry = a.IsLateEntry,
                        IsEarlyExit = a.IsEarlyExit
                    }).ToList();

                // Build status
                var todayAttendance = allAttendances.FirstOrDefault(a => a.Date == today);
                string todayStatus = "Not Checked In";
                DateTime? checkIn = null;
                DateTime? checkOut = null;
                bool onBreak = false;
                string breakStatus = "No Break";
                double totalBreakMinutes = 0;

                if (todayAttendance != null)
                {
                    checkIn = todayAttendance.CheckInTime;
                    checkOut = todayAttendance.CheckOutTime;
                    todayStatus = checkOut != null ? "Checked Out" : "Checked In";

                    // Load breaks for today
                    var todayBreaks = await _context.Breaks
                        .Where(b => b.AttendanceId == todayAttendance.AttendanceId)
                        .ToListAsync();

                    var activeBreak = todayBreaks.FirstOrDefault(b => b.BreakEndTime == null);
                    onBreak = activeBreak != null;
                    breakStatus = onBreak ? "On Break" : (todayBreaks.Any() ? "Break Finished" : "No Break");

                    totalBreakMinutes = todayBreaks
                        .Where(b => b.BreakEndTime != null)
                        .Sum(b => b.DurationMinutes);

                    if (onBreak)
                    {
                        totalBreakMinutes += (DateTime.Now - activeBreak!.BreakStartTime).TotalMinutes;
                    }
                }

                return Ok(new EmployeeDashboardStatsDto
                {
                    TodayStatus = todayStatus,
                    CheckInTime = checkIn,
                    CheckOutTime = checkOut,
                    OnBreak = onBreak,
                    BreakStatus = breakStatus,
                    TotalBreakMinutes = Math.Round(totalBreakMinutes, 2),
                    LeaveBalance = user.LeaveBalance,
                    AttendancePercentage = Math.Round(attendancePercentage, 1),
                    WorkingHoursThisWeek = Math.Round(hoursThisWeek, 2),
                    RecentHistory = recentHistory
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}
