using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AttendPro.Shared;

namespace AttendPro.Client.Services
{
    public class ApiService
    {
        private readonly HttpClient _httpClient;
        private string _token = string.Empty;

        public string Token
        {
            get => _token;
            set
            {
                _token = value;
                if (!string.IsNullOrEmpty(_token))
                {
                    _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);
                }
                else
                {
                    _httpClient.DefaultRequestHeaders.Authorization = null;
                }
            }
        }

        public int UserId { get; set; }
        public string EmployeeId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public UserRole Role { get; set; }
        public string Department { get; set; } = string.Empty;

        public ApiService()
        {
            // Connect to local HTTP backend
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri("http://localhost:5093/api/")
            };
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }

        // --- AUTHENTICATION ---
        public async Task<bool> LoginAsync(string email, string password)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync("auth/login", new LoginRequest { Email = email, Password = password });
                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
                    if (result != null)
                    {
                        Token = result.Token;
                        UserId = result.UserId;
                        EmployeeId = result.EmployeeId;
                        UserName = result.Name;
                        Email = result.Email;
                        Role = result.Role;
                        Department = result.Department;
                        return true;
                    }
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        public async Task<string> RegisterAsync(string employeeId, string name, string email, string password, string department)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync("auth/register", new RegisterRequest
                {
                    EmployeeId = employeeId,
                    Name = name,
                    Email = email,
                    Password = password,
                    Department = department
                });

                if (response.IsSuccessStatusCode)
                {
                    return "Success";
                }
                else
                {
                    return await response.Content.ReadAsStringAsync();
                }
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        public void Logout()
        {
            Token = string.Empty;
            UserId = 0;
            EmployeeId = string.Empty;
            UserName = string.Empty;
            Email = string.Empty;
            Role = UserRole.Employee;
            Department = string.Empty;
        }

        // --- PROFILE ---
        public async Task<UserDto?> GetProfileAsync()
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<UserDto>("profile");
            }
            catch
            {
                return null;
            }
        }

        public async Task<bool> UpdateProfileAsync(string name, string email, string phone, string address, string profilePicBase64)
        {
            try
            {
                var response = await _httpClient.PutAsJsonAsync("profile", new UpdateProfileRequest
                {
                    Name = name,
                    Email = email,
                    Phone = phone,
                    Address = address,
                    ProfilePicture = profilePicBase64
                });
                if (response.IsSuccessStatusCode)
                {
                    UserName = name;
                    Email = email;
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> ChangePasswordAsync(string oldPassword, string newPassword)
        {
            try
            {
                var response = await _httpClient.PutAsJsonAsync("profile/change-password", new ChangePasswordRequest
                {
                    OldPassword = oldPassword,
                    NewPassword = newPassword
                });
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        // --- ATTENDANCE ---
        public async Task<EmployeeDashboardStatsDto?> GetEmployeeDashboardStatsAsync()
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<EmployeeDashboardStatsDto>("attendance/analytics");
            }
            catch
            {
                return null;
            }
        }

        public async Task<bool> CheckInAsync()
        {
            try
            {
                var response = await _httpClient.PostAsync("attendance/check-in", null);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> CheckOutAsync(string remark = "")
        {
            try
            {
                var response = await _httpClient.PostAsync($"attendance/check-out?remark={Uri.EscapeDataString(remark)}", null);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> StartBreakAsync()
        {
            try
            {
                var response = await _httpClient.PostAsync("attendance/break/start", null);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> EndBreakAsync()
        {
            try
            {
                var response = await _httpClient.PostAsync("attendance/break/end", null);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<AttendanceDto>> GetAttendanceHistoryAsync()
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<List<AttendanceDto>>("attendance/history") ?? new List<AttendanceDto>();
            }
            catch
            {
                return new List<AttendanceDto>();
            }
        }

        // --- LEAVE MANAGEMENT ---
        public async Task<List<LeaveRequestDto>> GetMyLeavesAsync()
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<List<LeaveRequestDto>>("leave/my-requests") ?? new List<LeaveRequestDto>();
            }
            catch
            {
                return new List<LeaveRequestDto>();
            }
        }

        public async Task<bool> ApplyLeaveAsync(DateTime date, string leaveType, string reason)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync("leave/apply", new LeaveRequestDto
                {
                    LeaveDate = date,
                    LeaveType = leaveType,
                    Reason = reason
                });
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        // --- ADMIN PORTAL ---
        public async Task<DashboardStatsDto?> GetAdminDashboardStatsAsync()
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<DashboardStatsDto>("admin/dashboard-stats");
            }
            catch
            {
                return null;
            }
        }

        public async Task<List<UserDto>> GetUsersAsync()
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<List<UserDto>>("admin/users") ?? new List<UserDto>();
            }
            catch
            {
                return new List<UserDto>();
            }
        }

        public async Task<bool> CreateUserAsync(UserDto user)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync("admin/users", user);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> UpdateUserAsync(int userId, UserDto user)
        {
            try
            {
                var response = await _httpClient.PutAsJsonAsync($"admin/users/{userId}", user);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> DeleteUserAsync(int userId)
        {
            try
            {
                var response = await _httpClient.DeleteAsync($"admin/users/{userId}");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> ToggleUserStatusAsync(int userId)
        {
            try
            {
                var response = await _httpClient.PostAsync($"admin/users/{userId}/toggle-status", null);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<LeaveRequestDto>> GetPendingLeavesAsync()
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<List<LeaveRequestDto>>("leave/pending") ?? new List<LeaveRequestDto>();
            }
            catch
            {
                return new List<LeaveRequestDto>();
            }
        }

        public async Task<bool> RespondToLeaveAsync(int leaveId, LeaveStatus status, string remarks)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync($"leave/respond/{leaveId}", new LeaveResponseRequest
                {
                    Status = status,
                    AdminRemarks = remarks
                });
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<AttendanceDto>> MonitorAttendanceAsync(string name, string dept, DateTime? start, DateTime? end, string status)
        {
            try
            {
                var queryParams = new List<string>();
                if (!string.IsNullOrEmpty(name)) queryParams.Add($"employeeName={Uri.EscapeDataString(name)}");
                if (!string.IsNullOrEmpty(dept)) queryParams.Add($"department={Uri.EscapeDataString(dept)}");
                if (start.HasValue) queryParams.Add($"startDate={start.Value:yyyy-MM-dd}");
                if (end.HasValue) queryParams.Add($"endDate={end.Value:yyyy-MM-dd}");
                if (!string.IsNullOrEmpty(status)) queryParams.Add($"status={Uri.EscapeDataString(status)}");

                var url = "admin/attendance" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");
                return await _httpClient.GetFromJsonAsync<List<AttendanceDto>>(url) ?? new List<AttendanceDto>();
            }
            catch
            {
                return new List<AttendanceDto>();
            }
        }

        public async Task<List<LateEntryDto>> GetLateEntriesAsync()
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<List<LateEntryDto>>("admin/late-entries") ?? new List<LateEntryDto>();
            }
            catch
            {
                return new List<LateEntryDto>();
            }
        }

        public async Task<List<EarlyExitDto>> GetEarlyExitsAsync()
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<List<EarlyExitDto>>("admin/early-exits") ?? new List<EarlyExitDto>();
            }
            catch
            {
                return new List<EarlyExitDto>();
            }
        }

        public async Task<bool> AddEarlyExitRemarkAsync(int earlyExitId, string remark)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync($"admin/early-exits/{earlyExitId}/remark", remark);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        // --- REPORTS DOWNLOAD (Returns bytes) ---
        public async Task<byte[]?> DownloadExcelReportAsync(string name, string dept, DateTime? start, DateTime? end, string status)
        {
            try
            {
                var queryParams = new List<string>();
                if (!string.IsNullOrEmpty(name)) queryParams.Add($"employeeName={Uri.EscapeDataString(name)}");
                if (!string.IsNullOrEmpty(dept)) queryParams.Add($"department={Uri.EscapeDataString(dept)}");
                if (start.HasValue) queryParams.Add($"startDate={start.Value:yyyy-MM-dd}");
                if (end.HasValue) queryParams.Add($"endDate={end.Value:yyyy-MM-dd}");
                if (!string.IsNullOrEmpty(status)) queryParams.Add($"status={Uri.EscapeDataString(status)}");

                var url = "report/export/excel" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");
                var response = await _httpClient.GetAsync(url);
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadAsByteArrayAsync();
                }
                return null;
            }
            catch
            {
                return null;
            }
        }

        public async Task<byte[]?> DownloadPdfReportAsync(string name, string dept, DateTime? start, DateTime? end, string status)
        {
            try
            {
                var queryParams = new List<string>();
                if (!string.IsNullOrEmpty(name)) queryParams.Add($"employeeName={Uri.EscapeDataString(name)}");
                if (!string.IsNullOrEmpty(dept)) queryParams.Add($"department={Uri.EscapeDataString(dept)}");
                if (start.HasValue) queryParams.Add($"startDate={start.Value:yyyy-MM-dd}");
                if (end.HasValue) queryParams.Add($"endDate={end.Value:yyyy-MM-dd}");
                if (!string.IsNullOrEmpty(status)) queryParams.Add($"status={Uri.EscapeDataString(status)}");

                var url = "report/export/pdf" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");
                var response = await _httpClient.GetAsync(url);
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadAsByteArrayAsync();
                }
                return null;
            }
            catch
            {
                return null;
            }
        }
    }
}
