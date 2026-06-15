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
    public partial class AttendanceMonitorViewModel : BaseViewModel
    {
        [ObservableProperty]
        private string _filterName = string.Empty;

        [ObservableProperty]
        private string _filterDepartment = string.Empty;

        [ObservableProperty]
        private string _selectedStatus = "All";

        [ObservableProperty]
        private DateTime? _filterStartDate = DateTime.Today.AddDays(-7);

        [ObservableProperty]
        private DateTime? _filterEndDate = DateTime.Today;

        public ObservableCollection<AttendanceDto> Attendances { get; } = new ObservableCollection<AttendanceDto>();

        public ObservableCollection<string> StatusOptions { get; } = new ObservableCollection<string>
        {
            "All", "Present", "Late", "Early Exit", "On Leave", "Absent"
        };

        public AttendanceMonitorViewModel(ApiService apiService) : base(apiService)
        {
        }

        [RelayCommand]
        public async Task SearchAttendance()
        {
            IsBusy = true;
            string status = SelectedStatus == "All" ? string.Empty : SelectedStatus;
            var list = await ApiService.MonitorAttendanceAsync(FilterName, FilterDepartment, FilterStartDate, FilterEndDate, status);
            IsBusy = false;

            Attendances.Clear();
            foreach (var item in list)
            {
                Attendances.Add(item);
            }
        }

        [RelayCommand]
        private void ClearFilters()
        {
            FilterName = string.Empty;
            FilterDepartment = string.Empty;
            SelectedStatus = "All";
            FilterStartDate = DateTime.Today.AddDays(-7);
            FilterEndDate = DateTime.Today;
        }

        [RelayCommand]
        private async Task ReviewEarlyExit(AttendanceDto attendance)
        {
            if (attendance == null || !attendance.IsEarlyExit) return;

            string remark = await Application.Current!.MainPage!.DisplayPromptAsync("Early Exit Review", 
                $"Add review remarks / penalty info for {attendance.EmployeeName}'s early exit on {attendance.Date:yyyy-MM-dd}:", "Save", "Cancel");

            if (remark == null) return; // User cancelled

            IsBusy = true;
            var earlyExits = await ApiService.GetEarlyExitsAsync();
            var matchedExit = System.Linq.Enumerable.FirstOrDefault(earlyExits, ee => ee.UserId == attendance.UserId && ee.Date.Date == attendance.Date.Date);
            
            if (matchedExit != null)
            {
                bool success = await ApiService.AddEarlyExitRemarkAsync(matchedExit.EarlyExitId, remark);
                IsBusy = false;

                if (success)
                {
                    await Application.Current.MainPage.DisplayAlert("Success", "Early exit remark updated successfully.", "OK");
                    await SearchAttendance();
                }
                else
                {
                    await Application.Current.MainPage.DisplayAlert("Error", "Failed to update early exit remark.", "OK");
                }
            }
            else
            {
                IsBusy = false;
                await Application.Current.MainPage.DisplayAlert("Not Found", "Could not find the corresponding early exit record in logs.", "OK");
            }
        }
    }
}
