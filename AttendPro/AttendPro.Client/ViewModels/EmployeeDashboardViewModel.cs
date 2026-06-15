using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using AttendPro.Client.Services;
using AttendPro.Client.Views;
using AttendPro.Shared;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls;

namespace AttendPro.Client.ViewModels
{
    public partial class EmployeeDashboardViewModel : BaseViewModel
    {
        [ObservableProperty]
        private string _employeeName = string.Empty;

        [ObservableProperty]
        private string _employeeId = string.Empty;

        [ObservableProperty]
        private string _department = string.Empty;

        [ObservableProperty]
        private string _todayStatus = "Not Checked In";

        [ObservableProperty]
        private string _checkInTimeDisplay = "--:--";

        [ObservableProperty]
        private string _checkOutTimeDisplay = "--:--";

        [ObservableProperty]
        private string _breakStatus = "No Break";

        [ObservableProperty]
        private double _totalBreakMinutes;

        [ObservableProperty]
        private int _leaveBalance;

        [ObservableProperty]
        private double _attendancePercentage = 100.0;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(WeeklyHoursPercentage))]
        private double _workingHoursThisWeek;

        public double WeeklyHoursPercentage => Math.Clamp(WorkingHoursThisWeek / 40.0, 0.0, 1.0);

        public ObservableCollection<AttendanceDto> RecentHistory { get; } = new ObservableCollection<AttendanceDto>();

        public EmployeeDashboardViewModel(ApiService apiService) : base(apiService)
        {
            EmployeeName = apiService.UserName;
            EmployeeId = apiService.EmployeeId;
            Department = apiService.Department;
        }

        [RelayCommand]
        public async Task LoadDashboard()
        {
            IsBusy = true;
            var stats = await ApiService.GetEmployeeDashboardStatsAsync();
            IsBusy = false;

            if (stats != null)
            {
                TodayStatus = stats.TodayStatus;
                CheckInTimeDisplay = stats.CheckInTime?.ToString("hh:mm tt") ?? "--:--";
                CheckOutTimeDisplay = stats.CheckOutTime?.ToString("hh:mm tt") ?? "--:--";
                BreakStatus = stats.BreakStatus;
                TotalBreakMinutes = stats.TotalBreakMinutes;
                LeaveBalance = stats.LeaveBalance;
                AttendancePercentage = stats.AttendancePercentage;
                WorkingHoursThisWeek = stats.WorkingHoursThisWeek;

                RecentHistory.Clear();
                foreach (var item in stats.RecentHistory)
                {
                    RecentHistory.Add(item);
                }
            }
        }

        [RelayCommand]
        private async Task Logout()
        {
            bool confirm = await Application.Current!.MainPage!.DisplayAlert("Confirm Logout", "Are you sure you want to log out?", "Yes", "No");
            if (confirm)
            {
                ApiService.Logout();
                var loginPage = App.Services.GetRequiredService<LoginPage>();
                Application.Current.MainPage = new NavigationPage(loginPage);
            }
        }
    }
}
