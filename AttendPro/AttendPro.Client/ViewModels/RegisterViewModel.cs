using System.Threading.Tasks;
using AttendPro.Client.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls;

namespace AttendPro.Client.ViewModels
{
    public partial class RegisterViewModel : BaseViewModel
    {
        [ObservableProperty]
        private string _employeeId = string.Empty;

        [ObservableProperty]
        private string _name = string.Empty;

        [ObservableProperty]
        private string _email = string.Empty;

        [ObservableProperty]
        private string _password = string.Empty;

        [ObservableProperty]
        private string _department = string.Empty;

        public RegisterViewModel(ApiService apiService) : base(apiService)
        {
        }

        [RelayCommand]
        private async Task Register()
        {
            if (string.IsNullOrWhiteSpace(EmployeeId) || string.IsNullOrWhiteSpace(Name) ||
                string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password) ||
                string.IsNullOrWhiteSpace(Department))
            {
                await Application.Current!.MainPage!.DisplayAlert("Validation Error", "All fields are required.", "OK");
                return;
            }

            IsBusy = true;
            string result = await ApiService.RegisterAsync(EmployeeId, Name, Email, Password, Department);
            IsBusy = false;

            if (result == "Success")
            {
                await Application.Current!.MainPage!.DisplayAlert("Registration Successful", "You have registered successfully! You can now log in.", "OK");
                await Application.Current.MainPage.Navigation.PopAsync();
            }
            else
            {
                await Application.Current!.MainPage!.DisplayAlert("Registration Failed", result, "OK");
            }
        }

        [RelayCommand]
        private async Task NavigateToLogin()
        {
            await Application.Current!.MainPage!.Navigation.PopAsync();
        }
    }
}
