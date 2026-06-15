using System;
using System.IO;
using System.Threading.Tasks;
using AttendPro.Client.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace AttendPro.Client.ViewModels
{
    public partial class ProfileViewModel : BaseViewModel
    {
        [ObservableProperty]
        private string _employeeId = string.Empty;

        [ObservableProperty]
        private string _name = string.Empty;

        [ObservableProperty]
        private string _email = string.Empty;

        [ObservableProperty]
        private string _department = string.Empty;

        [ObservableProperty]
        private string _phone = string.Empty;

        [ObservableProperty]
        private string _address = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ProfileImageSource))]
        private string _profilePicture = string.Empty;

        [ObservableProperty]
        private string _oldPassword = string.Empty;

        [ObservableProperty]
        private string _newPassword = string.Empty;

        public ImageSource ProfileImageSource
        {
            get
            {
                if (string.IsNullOrWhiteSpace(ProfilePicture))
                {
                    // Fallback to a placeholder.
                    // Dotnet bot is default in MAUI templates
                    return ImageSource.FromFile("dotnet_bot.png");
                }

                try
                {
                    var bytes = Convert.FromBase64String(ProfilePicture);
                    return ImageSource.FromStream(() => new MemoryStream(bytes));
                }
                catch
                {
                    return ImageSource.FromFile("dotnet_bot.png");
                }
            }
        }

        public ProfileViewModel(ApiService apiService) : base(apiService)
        {
        }

        [RelayCommand]
        public async Task LoadProfile()
        {
            IsBusy = true;
            var profile = await ApiService.GetProfileAsync();
            IsBusy = false;

            if (profile != null)
            {
                EmployeeId = profile.EmployeeId;
                Name = profile.Name;
                Email = profile.Email;
                Department = profile.Department;
                Phone = profile.Phone;
                Address = profile.Address;
                ProfilePicture = profile.ProfilePicture;
            }
        }

        [RelayCommand]
        private async Task UpdateProfile()
        {
            if (string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(Email))
            {
                await Application.Current!.MainPage!.DisplayAlert("Validation Error", "Name and Email are required.", "OK");
                return;
            }

            IsBusy = true;
            bool success = await ApiService.UpdateProfileAsync(Name, Email, Phone, Address, ProfilePicture);
            IsBusy = false;

            if (success)
            {
                await Application.Current!.MainPage!.DisplayAlert("Success", "Profile updated successfully!", "OK");
                await LoadProfile();
            }
            else
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "Failed to update profile. Email might be in use.", "OK");
            }
        }

        [RelayCommand]
        private async Task ChangePassword()
        {
            if (string.IsNullOrWhiteSpace(OldPassword) || string.IsNullOrWhiteSpace(NewPassword))
            {
                await Application.Current!.MainPage!.DisplayAlert("Validation Error", "Please fill in both old and new passwords.", "OK");
                return;
            }

            IsBusy = true;
            bool success = await ApiService.ChangePasswordAsync(OldPassword, NewPassword);
            IsBusy = false;

            if (success)
            {
                await Application.Current!.MainPage!.DisplayAlert("Success", "Password changed successfully!", "OK");
                OldPassword = string.Empty;
                NewPassword = string.Empty;
            }
            else
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "Failed to change password. Make sure your old password is correct.", "OK");
            }
        }

        [RelayCommand]
        private async Task SelectProfilePicture()
        {
            try
            {
                var result = await FilePicker.Default.PickAsync(new PickOptions
                {
                    PickerTitle = "Select Profile Picture",
                    FileTypes = FilePickerFileType.Images
                });

                if (result != null)
                {
                    using (var stream = await result.OpenReadAsync())
                    using (var ms = new MemoryStream())
                    {
                        await stream.CopyToAsync(ms);
                        var bytes = ms.ToArray();
                        ProfilePicture = Convert.ToBase64String(bytes);
                    }
                }
            }
            catch (Exception ex)
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", $"Could not select image: {ex.Message}", "OK");
            }
        }
    }
}
