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
    public partial class AdminDashboardViewModel : BaseViewModel
    {
        [ObservableProperty]
        private int _totalEmployees;

        [ObservableProperty]
        private int _presentEmployees;

        [ObservableProperty]
        private int _absentEmployees;

        [ObservableProperty]
        private int _pendingLeaveRequests;

        [ObservableProperty]
        private int _lateEntriesToday;

        [ObservableProperty]
        private int _earlyExitsToday;

        public ObservableCollection<LeaveRequestDto> PendingLeaves { get; } = new ObservableCollection<LeaveRequestDto>();
        public ObservableCollection<AttendanceDto> RecentAttendances { get; } = new ObservableCollection<AttendanceDto>();

        public AdminDashboardViewModel(ApiService apiService) : base(apiService)
        {
        }

        [RelayCommand]
        public async Task LoadDashboard()
        {
            IsBusy = true;
            var stats = await ApiService.GetAdminDashboardStatsAsync();
            var pendingLeavesList = await ApiService.GetPendingLeavesAsync();
            IsBusy = false;

            if (stats != null)
            {
                TotalEmployees = stats.TotalEmployees;
                PresentEmployees = stats.PresentEmployees;
                AbsentEmployees = stats.AbsentEmployees;
                PendingLeaveRequests = stats.PendingLeaveRequests;
                LateEntriesToday = stats.LateEntriesToday;
                EarlyExitsToday = stats.EarlyExitsToday;

                RecentAttendances.Clear();
                foreach (var item in stats.RecentAttendances)
                {
                    RecentAttendances.Add(item);
                }
            }

            PendingLeaves.Clear();
            foreach (var item in pendingLeavesList)
            {
                PendingLeaves.Add(item);
            }
        }

        [RelayCommand]
        private async Task ApproveLeave(LeaveRequestDto request)
        {
            if (request == null) return;

            string remarks = await Application.Current!.MainPage!.DisplayPromptAsync("Approve Leave", "Enter approval remarks (optional):", "Approve", "Cancel");
            if (remarks == null) return; // User cancelled

            IsBusy = true;
            bool success = await ApiService.RespondToLeaveAsync(request.LeaveId, LeaveStatus.Approved, remarks);
            IsBusy = false;

            if (success)
            {
                await Application.Current!.MainPage!.DisplayAlert("Success", "Leave request approved.", "OK");
                await LoadDashboard();
            }
            else
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "Failed to approve leave request.", "OK");
            }
        }

        [RelayCommand]
        private async Task RejectLeave(LeaveRequestDto request)
        {
            if (request == null) return;

            string remarks = await Application.Current!.MainPage!.DisplayPromptAsync("Reject Leave", "Enter rejection remarks (required):", "Reject", "Cancel");
            if (remarks == null) return; // User cancelled
            if (string.IsNullOrWhiteSpace(remarks))
            {
                await Application.Current!.MainPage!.DisplayAlert("Validation Error", "Rejection remarks are required.", "OK");
                return;
            }

            IsBusy = true;
            bool success = await ApiService.RespondToLeaveAsync(request.LeaveId, LeaveStatus.Rejected, remarks);
            IsBusy = false;

            if (success)
            {
                await Application.Current!.MainPage!.DisplayAlert("Success", "Leave request rejected.", "OK");
                await LoadDashboard();
            }
            else
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "Failed to reject leave request.", "OK");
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
