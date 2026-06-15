using System;
using System.Collections.Generic;
using System.Linq;
using AttendPro.API.Utilities;
using AttendPro.Shared;

namespace AttendPro.API.Data
{
    public static class DbInitializer
    {
        public static void Initialize(AttendProDbContext context)
        {
            context.Database.EnsureCreated();

            // Look for any users.
            if (context.Users.Any())
            {
                return;   // DB has been seeded
            }

            // Seed Users
            var admin = new User
            {
                EmployeeId = "EMP001",
                Name = "HR Administrator",
                Email = "admin@attendpro.com",
                PasswordHash = PasswordHasher.HashPassword("AdminPassword123!"),
                Department = "HR",
                Role = UserRole.Admin,
                Status = UserStatus.Active,
                LeaveBalance = 15,
                Phone = "+15550100",
                Address = "100 Admin HQ, Silicon Valley"
            };

            var employee1 = new User
            {
                EmployeeId = "EMP002",
                Name = "John Doe",
                Email = "john@attendpro.com",
                PasswordHash = PasswordHasher.HashPassword("UserPassword123!"),
                Department = "IT",
                Role = UserRole.Employee,
                Status = UserStatus.Active,
                LeaveBalance = 12,
                Phone = "+15550101",
                Address = "202 Developer Way, San Francisco"
            };

            var employee2 = new User
            {
                EmployeeId = "EMP003",
                Name = "Alice Smith",
                Email = "alice@attendpro.com",
                PasswordHash = PasswordHasher.HashPassword("UserPassword123!"),
                Department = "IT",
                Role = UserRole.Employee,
                Status = UserStatus.Active,
                LeaveBalance = 15,
                Phone = "+15550102",
                Address = "303 UI/UX Blvd, Seattle"
            };

            context.Users.AddRange(admin, employee1, employee2);
            context.SaveChanges();

            // Seed Attendance and Breaks
            var baseDate = DateTime.Today.AddDays(-5);
            var random = new Random();

            // Seed 4 days of history
            for (int i = 0; i < 4; i++)
            {
                var date = baseDate.AddDays(i);
                if (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday)
                    continue;

                // --- Seed Employee 1 (John Doe) ---
                var checkInTime1 = date.AddHours(8).AddMinutes(random.Next(30, 75)); // 8:30 AM to 9:15 AM
                var checkOutTime1 = date.AddHours(17).AddMinutes(random.Next(0, 30)); // 5:00 PM to 5:30 PM
                bool isLate1 = checkInTime1.TimeOfDay > new TimeSpan(9, 0, 0);
                bool isEarly1 = checkOutTime1.TimeOfDay < new TimeSpan(17, 0, 0);

                var attendance1 = new Attendance
                {
                    UserId = employee1.UserId,
                    Date = date,
                    CheckInTime = checkInTime1,
                    CheckOutTime = checkOutTime1,
                    AttendanceStatus = isLate1 ? "Late" : "Present",
                    IsLateEntry = isLate1,
                    IsEarlyExit = isEarly1
                };

                context.Attendances.Add(attendance1);
                context.SaveChanges(); // Need to save to get AttendanceId for breaks

                // Seed Breaks
                var breakStart1 = date.AddHours(13).AddMinutes(random.Next(0, 15)); // 1:00 PM to 1:15 PM
                var breakEnd1 = breakStart1.AddMinutes(random.Next(45, 65)); // 45 to 65 mins break
                var duration1 = (breakEnd1 - breakStart1).TotalMinutes;

                var break1 = new Break
                {
                    AttendanceId = attendance1.AttendanceId,
                    BreakStartTime = breakStart1,
                    BreakEndTime = breakEnd1,
                    DurationMinutes = duration1
                };
                context.Breaks.Add(break1);

                // Calculate working hours
                var totalHours1 = (checkOutTime1 - checkInTime1).TotalHours - (duration1 / 60.0);
                attendance1.WorkingHours = Math.Max(0, Math.Round(totalHours1, 2));

                // Late Entry Record
                if (isLate1)
                {
                    context.LateEntries.Add(new LateEntry
                    {
                        UserId = employee1.UserId,
                        Date = date,
                        EntryTime = checkInTime1
                    });
                }

                // Early Exit Record
                if (isEarly1)
                {
                    context.EarlyExits.Add(new EarlyExit
                    {
                        UserId = employee1.UserId,
                        Date = date,
                        ExitTime = checkOutTime1,
                        Remark = "Checked out early"
                    });
                }

                // --- Seed Employee 2 (Alice Smith) ---
                // Wednesday she is absent (or leaves), other days present
                if (date.DayOfWeek == DayOfWeek.Wednesday)
                {
                    // Alice takes Leave
                    var leave = new LeaveRequest
                    {
                        UserId = employee2.UserId,
                        LeaveDate = date,
                        LeaveType = "Casual",
                        Reason = "Doctor appointment",
                        Status = LeaveStatus.Approved,
                        AdminRemarks = "Approved by Admin"
                    };
                    context.LeaveRequests.Add(leave);

                    var attendance2 = new Attendance
                    {
                        UserId = employee2.UserId,
                        Date = date,
                        AttendanceStatus = "On Leave",
                        WorkingHours = 0
                    };
                    context.Attendances.Add(attendance2);
                }
                else
                {
                    var checkInTime2 = date.AddHours(8).AddMinutes(random.Next(30, 58)); // Always on time
                    var checkOutTime2 = date.AddHours(17).AddMinutes(random.Next(5, 25)); 
                    
                    var attendance2 = new Attendance
                    {
                        UserId = employee2.UserId,
                        Date = date,
                        CheckInTime = checkInTime2,
                        CheckOutTime = checkOutTime2,
                        AttendanceStatus = "Present",
                        IsLateEntry = false,
                        IsEarlyExit = false
                    };

                    context.Attendances.Add(attendance2);
                    context.SaveChanges();

                    var breakStart2 = date.AddHours(13).AddMinutes(random.Next(0, 10));
                    var breakEnd2 = breakStart2.AddMinutes(random.Next(40, 55));
                    var duration2 = (breakEnd2 - breakStart2).TotalMinutes;

                    context.Breaks.Add(new Break
                    {
                        AttendanceId = attendance2.AttendanceId,
                        BreakStartTime = breakStart2,
                        BreakEndTime = breakEnd2,
                        DurationMinutes = duration2
                    });

                    var totalHours2 = (checkOutTime2 - checkInTime2).TotalHours - (duration2 / 60.0);
                    attendance2.WorkingHours = Math.Max(0, Math.Round(totalHours2, 2));
                }
            }

            // Seed one pending leave request for John Doe (for tomorrow or future)
            context.LeaveRequests.Add(new LeaveRequest
            {
                UserId = employee1.UserId,
                LeaveDate = DateTime.Today.AddDays(2),
                LeaveType = "Sick",
                Reason = "Dental checkout",
                Status = LeaveStatus.Pending
            });

            context.SaveChanges();
        }
    }
}
