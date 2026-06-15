using System;
using System.IO;
using System.Threading.Tasks;
using AttendPro.Client.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls;

namespace AttendPro.Client.ViewModels
{
    public partial class ReportsViewModel : BaseViewModel
    {
        [ObservableProperty]
        private string _filterName = string.Empty;

        [ObservableProperty]
        private string _filterDepartment = string.Empty;

        [ObservableProperty]
        private string _selectedStatus = "All";

        [ObservableProperty]
        private DateTime _filterStartDate = DateTime.Today.AddDays(-30);

        [ObservableProperty]
        private DateTime _filterEndDate = DateTime.Today;

        public System.Collections.ObjectModel.ObservableCollection<string> StatusOptions { get; } = new System.Collections.ObjectModel.ObservableCollection<string>
        {
            "All", "Present", "Late", "Early Exit", "On Leave", "Absent"
        };

        public ReportsViewModel(ApiService apiService) : base(apiService)
        {
        }

        [RelayCommand]
        private async Task DownloadExcel()
        {
            IsBusy = true;
            string status = SelectedStatus == "All" ? string.Empty : SelectedStatus;
            byte[]? bytes = await ApiService.DownloadExcelReportAsync(FilterName, FilterDepartment, FilterStartDate, FilterEndDate, status);
            IsBusy = false;

            if (bytes != null)
            {
                await SaveReportFile(bytes, $"AttendPro_Report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
            }
            else
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "Failed to generate Excel report.", "OK");
            }
        }

        [RelayCommand]
        private async Task DownloadPdf()
        {
            IsBusy = true;
            string status = SelectedStatus == "All" ? string.Empty : SelectedStatus;
            byte[]? bytes = await ApiService.DownloadPdfReportAsync(FilterName, FilterDepartment, FilterStartDate, FilterEndDate, status);
            IsBusy = false;

            if (bytes != null)
            {
                await SaveReportFile(bytes, $"AttendPro_Report_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");
            }
            else
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "Failed to generate PDF report.", "OK");
            }
        }

        private async Task SaveReportFile(byte[] bytes, string fileName)
        {
            try
            {
                string downloadsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                if (!Directory.Exists(downloadsPath))
                {
                    downloadsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                }

                string fullPath = Path.Combine(downloadsPath, fileName);
                await File.WriteAllBytesAsync(fullPath, bytes);

                await Application.Current!.MainPage!.DisplayAlert("Report Downloaded", 
                    $"Report saved successfully to:\n{fullPath}", "OK");
            }
            catch (Exception ex)
            {
                await Application.Current!.MainPage!.DisplayAlert("Save Error", 
                    $"Could not save file: {ex.Message}", "OK");
            }
        }

        [RelayCommand]
        private void ClearFilters()
        {
            FilterName = string.Empty;
            FilterDepartment = string.Empty;
            SelectedStatus = "All";
            FilterStartDate = DateTime.Today.AddDays(-30);
            FilterEndDate = DateTime.Today;
        }
    }
}
