using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AttendPro.Shared;

namespace AttendPro.API.Data
{
    public class User
    {
        [Key]
        public int UserId { get; set; }

        [Required]
        [MaxLength(50)]
        public string EmployeeId { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [MaxLength(100)]
        public string Department { get; set; } = string.Empty;

        [Required]
        public UserRole Role { get; set; } = UserRole.Employee;

        [Required]
        public UserStatus Status { get; set; } = UserStatus.Active;

        public int LeaveBalance { get; set; } = 15; // Default annual leave balance

        [MaxLength(20)]
        public string Phone { get; set; } = string.Empty;

        [MaxLength(250)]
        public string Address { get; set; } = string.Empty;

        public string ProfilePicture { get; set; } = string.Empty; // Base64 encoded

        public List<Attendance> Attendances { get; set; } = new List<Attendance>();
        public List<LeaveRequest> LeaveRequests { get; set; } = new List<LeaveRequest>();
        public List<LateEntry> LateEntries { get; set; } = new List<LateEntry>();
        public List<EarlyExit> EarlyExits { get; set; } = new List<EarlyExit>();
    }

    public class Attendance
    {
        [Key]
        public int AttendanceId { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }

        [Required]
        [Column(TypeName = "date")]
        public DateTime Date { get; set; }

        public DateTime? CheckInTime { get; set; }

        public DateTime? CheckOutTime { get; set; }

        public double WorkingHours { get; set; }

        [Required]
        [MaxLength(50)]
        public string AttendanceStatus { get; set; } = "Present"; // Present, Late, Absent, OnLeave

        public bool IsLateEntry { get; set; }

        public bool IsEarlyExit { get; set; }

        public List<Break> Breaks { get; set; } = new List<Break>();
    }

    public class Break
    {
        [Key]
        public int BreakId { get; set; }

        [Required]
        public int AttendanceId { get; set; }

        [ForeignKey("AttendanceId")]
        public Attendance? Attendance { get; set; }

        [Required]
        public DateTime BreakStartTime { get; set; }

        public DateTime? BreakEndTime { get; set; }

        public double DurationMinutes { get; set; }
    }

    public class LeaveRequest
    {
        [Key]
        public int LeaveId { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }

        [Required]
        [Column(TypeName = "date")]
        public DateTime LeaveDate { get; set; }

        [Required]
        [MaxLength(50)]
        public string LeaveType { get; set; } = string.Empty; // Sick, Casual, Annual

        [Required]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;

        [Required]
        public LeaveStatus Status { get; set; } = LeaveStatus.Pending;

        [MaxLength(500)]
        public string AdminRemarks { get; set; } = string.Empty;
    }

    public class LateEntry
    {
        [Key]
        public int LateEntryId { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }

        [Required]
        [Column(TypeName = "date")]
        public DateTime Date { get; set; }

        [Required]
        public DateTime EntryTime { get; set; }
    }

    public class EarlyExit
    {
        [Key]
        public int EarlyExitId { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }

        [Required]
        [Column(TypeName = "date")]
        public DateTime Date { get; set; }

        [Required]
        public DateTime ExitTime { get; set; }

        [MaxLength(500)]
        public string Remark { get; set; } = string.Empty;
    }
}
