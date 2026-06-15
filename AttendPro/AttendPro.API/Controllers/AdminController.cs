using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AttendPro.API.Data;
using AttendPro.API.Utilities;
using AttendPro.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AttendPro.API.Controllers
{
    [Authorize(Roles = "Admin")]
    [ApiController]
    [Route("api/[controller]")]
    public class AdminController : ControllerBase
    {
        private readonly AttendProDbContext _context;

        public AdminController(AttendProDbContext context)
        {
            _context = context;
        }

        // --- DASHBOARD STATS ---
        [HttpGet("dashboard-stats")]
        public async Task<IActionResult> GetDashboardStats()
        {
            try
            {
                var today = DateTime.Today;
                var totalEmployees = await _context.Users.CountAsync(u => u.Role == UserRole.Employee);
                var activeEmployeesCount = await _context.Users.CountAsync(u => u.Role == UserRole.Employee && u.Status == UserStatus.Active);
                
                var todayAttendance = await _context.Attendances
                    .Include(a => a.User)
                    .Where(a => a.Date == today)
                    .ToListAsync();

                var presentCount = todayAttendance.Count(a => a.AttendanceStatus == "Present" || a.AttendanceStatus == "Late" || a.AttendanceStatus == "Early Exit");
                var onLeaveCount = todayAttendance.Count(a => a.AttendanceStatus == "On Leave");
                
                var absentCount = Math.Max(0, activeEmployeesCount - presentCount - onLeaveCount);

                var pendingLeaves = await _context.LeaveRequests.CountAsync(l => l.Status == LeaveStatus.Pending);
                var lateEntriesToday = await _context.LateEntries.CountAsync(le => le.Date == today);
                var earlyExitsToday = await _context.EarlyExits.CountAsync(ee => ee.Date == today);

                var recentAttendances = todayAttendance
                    .OrderByDescending(a => a.CheckInTime)
                    .Take(10)
                    .Select(a => new AttendanceDto
                    {
                        AttendanceId = a.AttendanceId,
                        UserId = a.UserId,
                        EmployeeName = a.User != null ? a.User.Name : "Unknown",
                        EmployeeId = a.User != null ? a.User.EmployeeId : "",
                        Department = a.User != null ? a.User.Department : "",
                        Date = a.Date,
                        CheckInTime = a.CheckInTime,
                        CheckOutTime = a.CheckOutTime,
                        WorkingHours = a.WorkingHours,
                        AttendanceStatus = a.AttendanceStatus,
                        IsLateEntry = a.IsLateEntry,
                        IsEarlyExit = a.IsEarlyExit
                    }).ToList();

                return Ok(new DashboardStatsDto
                {
                    TotalEmployees = totalEmployees,
                    PresentEmployees = presentCount,
                    AbsentEmployees = absentCount,
                    PendingLeaveRequests = pendingLeaves,
                    LateEntriesToday = lateEntriesToday,
                    EarlyExitsToday = earlyExitsToday,
                    RecentAttendances = recentAttendances
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // --- USER MANAGEMENT (CRUD) ---
        [HttpGet("users")]
        public async Task<IActionResult> GetAllUsers()
        {
            try
            {
                var users = await _context.Users
                    .OrderBy(u => u.EmployeeId)
                    .Select(u => new UserDto
                    {
                        UserId = u.UserId,
                        EmployeeId = u.EmployeeId,
                        Name = u.Name,
                        Email = u.Email,
                        Department = u.Department,
                        Role = u.Role,
                        Status = u.Status,
                        LeaveBalance = u.LeaveBalance,
                        Phone = u.Phone,
                        Address = u.Address,
                        ProfilePicture = u.ProfilePicture
                    })
                    .ToListAsync();

                return Ok(users);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPost("users")]
        public async Task<IActionResult> CreateUser([FromBody] UserDto dto)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(dto.EmployeeId) || string.IsNullOrWhiteSpace(dto.Name) || 
                    string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
                {
                    return BadRequest("Employee ID, Name, Email, and Password are required.");
                }

                if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                {
                    return BadRequest("Email already exists.");
                }

                if (await _context.Users.AnyAsync(u => u.EmployeeId == dto.EmployeeId))
                {
                    return BadRequest("Employee ID already exists.");
                }

                var newUser = new User
                {
                    EmployeeId = dto.EmployeeId,
                    Name = dto.Name,
                    Email = dto.Email,
                    PasswordHash = PasswordHasher.HashPassword(dto.Password),
                    Department = dto.Department,
                    Role = dto.Role,
                    Status = dto.Status,
                    LeaveBalance = dto.LeaveBalance > 0 ? dto.LeaveBalance : 15,
                    Phone = dto.Phone,
                    Address = dto.Address,
                    ProfilePicture = dto.ProfilePicture
                };

                _context.Users.Add(newUser);
                await _context.SaveChangesAsync();

                return Ok(new { Message = "User created successfully.", UserId = newUser.UserId });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPut("users/{userId}")]
        public async Task<IActionResult> UpdateUser(int userId, [FromBody] UserDto dto)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null) return NotFound("User not found.");

                if (string.IsNullOrWhiteSpace(dto.EmployeeId) || string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Email))
                {
                    return BadRequest("Employee ID, Name, and Email are required.");
                }

                if (user.Email != dto.Email && await _context.Users.AnyAsync(u => u.Email == dto.Email))
                {
                    return BadRequest("Email already exists.");
                }

                if (user.EmployeeId != dto.EmployeeId && await _context.Users.AnyAsync(u => u.EmployeeId == dto.EmployeeId))
                {
                    return BadRequest("Employee ID already exists.");
                }

                user.EmployeeId = dto.EmployeeId;
                user.Name = dto.Name;
                user.Email = dto.Email;
                user.Department = dto.Department;
                user.Role = dto.Role;
                user.Status = dto.Status;
                user.LeaveBalance = dto.LeaveBalance;
                user.Phone = dto.Phone;
                user.Address = dto.Address;

                if (!string.IsNullOrEmpty(dto.Password))
                {
                    user.PasswordHash = PasswordHasher.HashPassword(dto.Password);
                }

                if (!string.IsNullOrEmpty(dto.ProfilePicture))
                {
                    user.ProfilePicture = dto.ProfilePicture;
                }

                await _context.SaveChangesAsync();

                return Ok("User updated successfully.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpDelete("users/{userId}")]
        public async Task<IActionResult> DeleteUser(int userId)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null) return NotFound("User not found.");

                _context.Users.Remove(user);
                await _context.SaveChangesAsync();

                return Ok("User deleted successfully.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPost("users/{userId}/toggle-status")]
        public async Task<IActionResult> ToggleUserStatus(int userId)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null) return NotFound("User not found.");

                user.Status = user.Status == UserStatus.Active ? UserStatus.Inactive : UserStatus.Active;
                await _context.SaveChangesAsync();

                return Ok(new { Message = $"User is now {user.Status.ToString().ToLower()}.", Status = user.Status });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // --- ATTENDANCE MONITORING ---
        [HttpGet("attendance")]
        public async Task<IActionResult> MonitorAttendance(
            [FromQuery] string? employeeName,
            [FromQuery] string? department,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] string? status)
        {
            try
            {
                var query = _context.Attendances
                    .Include(a => a.User)
                    .Include(a => a.Breaks)
                    .AsQueryable();

                if (!string.IsNullOrEmpty(employeeName))
                {
                    query = query.Where(a => a.User != null && a.User.Name.Contains(employeeName));
                }

                if (!string.IsNullOrEmpty(department))
                {
                    query = query.Where(a => a.User != null && a.User.Department == department);
                }

                if (startDate.HasValue)
                {
                    query = query.Where(a => a.Date >= startDate.Value.Date);
                }

                if (endDate.HasValue)
                {
                    query = query.Where(a => a.Date <= endDate.Value.Date);
                }

                if (!string.IsNullOrEmpty(status))
                {
                    query = query.Where(a => a.AttendanceStatus == status);
                }

                var list = await query
                    .OrderByDescending(a => a.Date)
                    .ThenByDescending(a => a.CheckInTime)
                    .Select(a => new AttendanceDto
                    {
                        AttendanceId = a.AttendanceId,
                        UserId = a.UserId,
                        EmployeeName = a.User != null ? a.User.Name : "Unknown",
                        EmployeeId = a.User != null ? a.User.EmployeeId : "",
                        Department = a.User != null ? a.User.Department : "",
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

                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("late-entries")]
        public async Task<IActionResult> GetLateEntries()
        {
            try
            {
                var lateEntries = await _context.LateEntries
                    .Include(le => le.User)
                    .OrderByDescending(le => le.Date)
                    .Select(le => new LateEntryDto
                    {
                        LateEntryId = le.LateEntryId,
                        UserId = le.UserId,
                        EmployeeName = le.User != null ? le.User.Name : "Unknown",
                        EmployeeId = le.User != null ? le.User.EmployeeId : "",
                        Department = le.User != null ? le.User.Department : "",
                        Date = le.Date,
                        EntryTime = le.EntryTime
                    })
                    .ToListAsync();

                return Ok(lateEntries);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("early-exits")]
        public async Task<IActionResult> GetEarlyExits()
        {
            try
            {
                var earlyExits = await _context.EarlyExits
                    .Include(ee => ee.User)
                    .OrderByDescending(ee => ee.Date)
                    .Select(ee => new EarlyExitDto
                    {
                        EarlyExitId = ee.EarlyExitId,
                        UserId = ee.UserId,
                        EmployeeName = ee.User != null ? ee.User.Name : "Unknown",
                        EmployeeId = ee.User != null ? ee.User.EmployeeId : "",
                        Department = ee.User != null ? ee.User.Department : "",
                        Date = ee.Date,
                        ExitTime = ee.ExitTime,
                        Remark = ee.Remark
                    })
                    .ToListAsync();

                return Ok(earlyExits);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPost("early-exits/{earlyExitId}/remark")]
        public async Task<IActionResult> AddEarlyExitRemark(int earlyExitId, [FromBody] string remark)
        {
            try
            {
                var earlyExit = await _context.EarlyExits.FindAsync(earlyExitId);
                if (earlyExit == null) return NotFound("Early exit record not found.");

                earlyExit.Remark = remark;
                await _context.SaveChangesAsync();

                return Ok("Remark added successfully.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}
