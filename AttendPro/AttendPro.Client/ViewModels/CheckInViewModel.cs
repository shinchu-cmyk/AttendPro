using System;
using System.Threading.Tasks;
using AttendPro.Client.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls;

namespace AttendPro.Client.ViewModels
{
    public partial class CheckInViewModel : BaseViewModel
    {
        [ObservableProperty]
        private string _currentTime = DateTime.Now.ToString("hh:mm:ss tt");

        [ObservableProperty]
        private string _currentDate = DateTime.Now.ToString("dddd, dd MMMM yyyy");

        [ObservableProperty]
        private string _statusMessage = "Loading status...";

        [ObservableProperty]
        private bool _canCheckIn;

        [ObservableProperty]
        private bool _canCheckOut;

        [ObservableProperty]
        private bool _canStartBreak;

        [ObservableProperty]
        private bool _canEndBreak;

        [ObservableProperty]
        private string _checkInTimeLabel = "Check-In: --:--";

        [ObservableProperty]
        private string _checkOutTimeLabel = "Check-Out: --:--";

        [ObservableProperty]
        private string _breakTimeLabel = "Breaks: 0 mins";

        [ObservableProperty]
        private string _earlyExitRemark = string.Empty;

        [ObservableProperty]
        private bool _showEarlyExitRemarkInput;

        private readonly IDispatcherTimer _timer;

        public CheckInViewModel(ApiService apiService) : base(apiService)
        {
            _timer = Application.Current!.Dispatcher.CreateTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += (s, e) =>
            {
                CurrentTime = DateTime.Now.ToString("hh:mm:ss tt");
                CurrentDate = DateTime.Now.ToString("dddd, dd MMMM yyyy");
            };
            _timer.Start();
        }

        [RelayCommand]
        public async Task LoadStatus()
        {
            IsBusy = true;
            var todayStatus = await ApiService.GetEmployeeDashboardStatsAsync();
            IsBusy = false;

            if (todayStatus != null)
            {
                CheckInTimeLabel = todayStatus.CheckInTime != null 
                    ? $"Check-In: {todayStatus.CheckInTime.Value.ToString("hh:mm tt")}" 
                    : "Check-In: --:--";

                CheckOutTimeLabel = todayStatus.CheckOutTime != null 
                    ? $"Check-Out: {todayStatus.CheckOutTime.Value.ToString("hh:mm tt")}" 
                    : "Check-Out: --:--";

                BreakTimeLabel = $"Breaks: {Math.Round(todayStatus.TotalBreakMinutes, 1)} mins";

                if (todayStatus.TodayStatus == "Not Checked In")
                {
                    StatusMessage = "You have not checked in today.";
                    CanCheckIn = true;
                    CanCheckOut = false;
                    CanStartBreak = false;
                    CanEndBreak = false;
                    ShowEarlyExitRemarkInput = false;
                }
                else if (todayStatus.TodayStatus == "Checked In")
                {
                    if (todayStatus.OnBreak)
                    {
                        StatusMessage = "You are currently on a break.";
                        CanCheckIn = false;
                        CanCheckOut = false;
                        CanStartBreak = false;
                        CanEndBreak = true;
                    }
                    else
                    {
                        StatusMessage = "You are checked in and working.";
                        CanCheckIn = false;
                        CanCheckOut = true;
                        CanStartBreak = true;
                        CanEndBreak = false;

                        // Check if early exit is applicable (before 5 PM)
                        ShowEarlyExitRemarkInput = DateTime.Now.Hour < 17;
                    }
                }
                else if (todayStatus.TodayStatus == "Checked Out")
                {
                    StatusMessage = "You have completed your shift and checked out.";
                    CanCheckIn = false;
                    CanCheckOut = false;
                    CanStartBreak = false;
                    CanEndBreak = false;
                    ShowEarlyExitRemarkInput = false;
                }
            }
        }

        [RelayCommand]
        private async Task CheckIn()
        {
            IsBusy = true;
            bool success = await ApiService.CheckInAsync();
            IsBusy = false;

            if (success)
            {
                await Application.Current!.MainPage!.DisplayAlert("Success", "Checked in successfully!", "OK");
                await LoadStatus();
            }
            else
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "Check-in failed.", "OK");
            }
        }

        [RelayCommand]
        private async Task CheckOut()
        {
            // If before 5 PM, request a remark
            if (DateTime.Now.Hour < 17 && string.IsNullOrWhiteSpace(EarlyExitRemark))
            {
                await Application.Current!.MainPage!.DisplayAlert("Early Exit Remark Required", "You are checking out before 5:00 PM. Please enter an early exit reason in the text box first.", "OK");
                return;
            }

            IsBusy = true;
            bool success = await ApiService.CheckOutAsync(EarlyExitRemark);
            IsBusy = false;

            if (success)
            {
                await Application.Current!.MainPage!.DisplayAlert("Success", "Checked out successfully!", "OK");
                EarlyExitRemark = string.Empty;
                await LoadStatus();
            }
            else
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "Check-out failed.", "OK");
            }
        }

        [RelayCommand]
        private async Task StartBreak()
        {
            IsBusy = true;
            bool success = await ApiService.StartBreakAsync();
            IsBusy = false;

            if (success)
            {
                await Application.Current!.MainPage!.DisplayAlert("Success", "Break started.", "OK");
                await LoadStatus();
            }
            else
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "Failed to start break.", "OK");
            }
        }

        [RelayCommand]
        private async Task EndBreak()
        {
            IsBusy = true;
            bool success = await ApiService.EndBreakAsync();
            IsBusy = false;

            if (success)
            {
                await Application.Current!.MainPage!.DisplayAlert("Success", "Break ended.", "OK");
                await LoadStatus();
            }
            else
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "Failed to end break.", "OK");
            }
        }
    }
}
