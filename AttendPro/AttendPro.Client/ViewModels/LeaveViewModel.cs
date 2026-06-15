using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using AttendPro.Client.Services;
using AttendPro.Shared;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls;

namespace AttendPro.Client.ViewModels
{
    public partial class LeaveViewModel : BaseViewModel
    {
        [ObservableProperty]
        private DateTime _leaveDate = DateTime.Today.AddDays(1);

        [ObservableProperty]
        private DateTime _minDate = DateTime.Today.AddDays(1);

        [ObservableProperty]
        private string _selectedLeaveType = "Casual";

        [ObservableProperty]
        private string _reason = string.Empty;

        public ObservableCollection<LeaveRequestDto> MyLeaveRequests { get; } = new ObservableCollection<LeaveRequestDto>();

        public LeaveViewModel(ApiService apiService) : base(apiService)
        {
        }

        [RelayCommand]
        public async Task LoadLeaves()
        {
            IsBusy = true;
            var list = await ApiService.GetMyLeavesAsync();
            IsBusy = false;

            MyLeaveRequests.Clear();
            foreach (var item in list)
            {
                MyLeaveRequests.Add(item);
            }
        }

        [RelayCommand]
        private async Task ApplyLeave()
        {
            if (string.IsNullOrWhiteSpace(Reason))
            {
                await Application.Current!.MainPage!.DisplayAlert("Validation Error", "Please provide a reason for the leave.", "OK");
                return;
            }

            if (LeaveDate.Date <= DateTime.Today)
            {
                await Application.Current!.MainPage!.DisplayAlert("Validation Error", "Leave must be applied at least 1 day in advance.", "OK");
                return;
            }

            IsBusy = true;
            bool success = await ApiService.ApplyLeaveAsync(LeaveDate, SelectedLeaveType, Reason);
            IsBusy = false;

            if (success)
            {
                await Application.Current!.MainPage!.DisplayAlert("Success", "Leave request submitted successfully!", "OK");
                Reason = string.Empty;
                await LoadLeaves();
            }
            else
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "Failed to submit leave request. Check your leave balance or if you already applied for this date.", "OK");
            }
        }
    }
}
