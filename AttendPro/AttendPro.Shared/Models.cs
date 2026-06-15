using System;
using System.Collections.Generic;

namespace AttendPro.Shared
{
    // Authentication Models
    public class LoginRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class LoginResponse
    {
        public string Token { get; set; } = string.Empty;
        public int UserId { get; set; }
        public string EmployeeId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public UserRole Role { get; set; }
        public UserStatus Status { get; set; }
        public string Department { get; set; } = string.Empty;
    }

    public class RegisterRequest
    {
        public string EmployeeId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
    }

    // User / Profile Models
    public class UserDto
    {
        public int UserId { get; set; }
        public string EmployeeId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty; // Only used when admin creates/updates user
        public string Department { get; set; } = string.Empty;
        public UserRole Role { get; set; }
        public UserStatus Status { get; set; }
        public int LeaveBalance { get; set; }
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string ProfilePicture { get; set; } = string.Empty; // Base64 encoded string
    }

    public class UpdateProfileRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string ProfilePicture { get; set; } = string.Empty; // Base64 encoded string
    }

    public class ChangePasswordRequest
    {
        public string OldPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    // Attendance & Break Models
    public class AttendanceDto
    {
        public int AttendanceId { get; set; }
        public int UserId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string EmployeeId { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; }
        public double WorkingHours { get; set; }
        public string AttendanceStatus { get; set; } = "Absent";
        public bool IsLateEntry { get; set; }
        public bool IsEarlyExit { get; set; }
        public List<BreakDto> Breaks { get; set; } = new List<BreakDto>();
    }

    public class BreakDto
    {
        public int BreakId { get; set; }
        public int AttendanceId { get; set; }
        public DateTime BreakStartTime { get; set; }
        public DateTime? BreakEndTime { get; set; }
        public double DurationMinutes { get; set; }
    }

    // Leave Models
    public class LeaveRequestDto
    {
        public int LeaveId { get; set; }
        public int UserId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string EmployeeId { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public DateTime LeaveDate { get; set; }
        public string LeaveType { get; set; } = string.Empty; // Sick, Casual, Annual
        public string Reason { get; set; } = string.Empty;
        public LeaveStatus Status { get; set; } = LeaveStatus.Pending;
        public string AdminRemarks { get; set; } = string.Empty;
    }

    public class LeaveResponseRequest
    {
        public LeaveStatus Status { get; set; }
        public string AdminRemarks { get; set; } = string.Empty;
    }

    // Late Entry and Early Exit Models
    public class LateEntryDto
    {
        public int LateEntryId { get; set; }
        public int UserId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string EmployeeId { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public DateTime EntryTime { get; set; }
    }

    public class EarlyExitDto
    {
        public int EarlyExitId { get; set; }
        public int UserId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string EmployeeId { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public DateTime ExitTime { get; set; }
        public string Remark { get; set; } = string.Empty;
    }

    // Dashboard Statistics Models
    public class DashboardStatsDto
    {
        public int TotalEmployees { get; set; }
        public int PresentEmployees { get; set; }
        public int AbsentEmployees { get; set; }
        public int PendingLeaveRequests { get; set; }
        public int LateEntriesToday { get; set; }
        public int EarlyExitsToday { get; set; }
        public List<AttendanceDto> RecentAttendances { get; set; } = new List<AttendanceDto>();
    }

    public class EmployeeDashboardStatsDto
    {
        public string TodayStatus { get; set; } = "Not Checked In"; // Checked In, Checked Out, On Break, Not Checked In
        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; }
        public bool OnBreak { get; set; }
        public string BreakStatus { get; set; } = "No Break"; // On Break, Break Finished, No Break
        public double TotalBreakMinutes { get; set; }
        public int LeaveBalance { get; set; }
        public double AttendancePercentage { get; set; }
        public double WorkingHoursThisWeek { get; set; }
        public List<AttendanceDto> RecentHistory { get; set; } = new List<AttendanceDto>();
    }
}
