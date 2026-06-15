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
    public partial class LoginViewModel : BaseViewModel
    {
        [ObservableProperty]
        private string _email = string.Empty;

        [ObservableProperty]
        private string _password = string.Empty;

        public LoginViewModel(ApiService apiService) : base(apiService)
        {
            // Seed quick login email for development ease
            Email = "john@attendpro.com";
            Password = "UserPassword123!";
        }

        [RelayCommand]
        private async Task Login()
        {
            if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
            {
                await Application.Current!.MainPage!.DisplayAlert("Validation Error", "Please enter both Email and Password.", "OK");
                return;
            }

            IsBusy = true;
            bool success = await ApiService.LoginAsync(Email, Password);
            IsBusy = false;

            if (success)
            {
                if (ApiService.Role == UserRole.Admin)
                {
                    var adminShell = App.Services.GetRequiredService<AdminShell>();
                    Application.Current!.MainPage = adminShell;
                }
                else
                {
                    var employeeShell = App.Services.GetRequiredService<EmployeeShell>();
                    Application.Current!.MainPage = employeeShell;
                }
            }
            else
            {
                await Application.Current!.MainPage!.DisplayAlert("Login Failed", "Invalid email or password.", "OK");
            }
        }

        [RelayCommand]
        private async Task NavigateToRegister()
        {
            var registerPage = App.Services.GetRequiredService<RegisterPage>();
            await Application.Current!.MainPage!.Navigation.PushAsync(registerPage);
        }

        [RelayCommand]
        private void ShortcutAdmin()
        {
            Email = "admin@attendpro.com";
            Password = "AdminPassword123!";
        }

        [RelayCommand]
        private void ShortcutEmployee()
        {
            Email = "john@attendpro.com";
            Password = "UserPassword123!";
        }
    }
}
