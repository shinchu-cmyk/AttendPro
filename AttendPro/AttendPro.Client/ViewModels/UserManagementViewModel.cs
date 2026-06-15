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
    public partial class UserManagementViewModel : BaseViewModel
    {
        public ObservableCollection<UserDto> Users { get; } = new ObservableCollection<UserDto>();

        [ObservableProperty]
        private UserDto? _selectedUser;

        // Form fields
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

        [ObservableProperty]
        private string _phone = string.Empty;

        [ObservableProperty]
        private string _address = string.Empty;

        [ObservableProperty]
        private UserRole _selectedRole = UserRole.Employee;

        [ObservableProperty]
        private UserStatus _selectedStatus = UserStatus.Active;

        [ObservableProperty]
        private int _leaveBalance = 15;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsNotEditMode))]
        private bool _isEditMode;

        public bool IsNotEditMode => !IsEditMode;

        public UserManagementViewModel(ApiService apiService) : base(apiService)
        {
        }

        [RelayCommand]
        public async Task LoadUsers()
        {
            IsBusy = true;
            var list = await ApiService.GetUsersAsync();
            IsBusy = false;

            Users.Clear();
            foreach (var item in list)
            {
                // Exclude current logged in user from being edited/deleted here if they want, but let's list all users
                Users.Add(item);
            }
        }

        [RelayCommand]
        private void SelectUserForEdit(UserDto user)
        {
            if (user == null) return;

            SelectedUser = user;
            EmployeeId = user.EmployeeId;
            Name = user.Name;
            Email = user.Email;
            Password = string.Empty; // Don't show password hash
            Department = user.Department;
            Phone = user.Phone;
            Address = user.Address;
            SelectedRole = user.Role;
            SelectedStatus = user.Status;
            LeaveBalance = user.LeaveBalance;
            IsEditMode = true;
        }

        [RelayCommand]
        private void ClearForm()
        {
            SelectedUser = null;
            EmployeeId = string.Empty;
            Name = string.Empty;
            Email = string.Empty;
            Password = string.Empty;
            Department = string.Empty;
            Phone = string.Empty;
            Address = string.Empty;
            SelectedRole = UserRole.Employee;
            SelectedStatus = UserStatus.Active;
            LeaveBalance = 15;
            IsEditMode = false;
        }

        [RelayCommand]
        private async Task SaveUser()
        {
            if (string.IsNullOrWhiteSpace(EmployeeId) || string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(Email))
            {
                await Application.Current!.MainPage!.DisplayAlert("Validation Error", "Employee ID, Name and Email are required.", "OK");
                return;
            }

            if (!IsEditMode && string.IsNullOrWhiteSpace(Password))
            {
                await Application.Current!.MainPage!.DisplayAlert("Validation Error", "Password is required for new users.", "OK");
                return;
            }

            var userDto = new UserDto
            {
                EmployeeId = EmployeeId,
                Name = Name,
                Email = Email,
                Password = Password,
                Department = Department,
                Phone = Phone,
                Address = Address,
                Role = SelectedRole,
                Status = SelectedStatus,
                LeaveBalance = LeaveBalance
            };

            IsBusy = true;
            bool success;
            if (IsEditMode && SelectedUser != null)
            {
                success = await ApiService.UpdateUserAsync(SelectedUser.UserId, userDto);
            }
            else
            {
                success = await ApiService.CreateUserAsync(userDto);
            }
            IsBusy = false;

            if (success)
            {
                await Application.Current!.MainPage!.DisplayAlert("Success", IsEditMode ? "User updated successfully!" : "User created successfully!", "OK");
                ClearForm();
                await LoadUsers();
            }
            else
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "Failed to save user. Check for unique Email and Employee ID.", "OK");
            }
        }

        [RelayCommand]
        private async Task DeleteUser(UserDto user)
        {
            if (user == null) return;

            if (user.UserId == ApiService.UserId)
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "You cannot delete your own account.", "OK");
                return;
            }

            bool confirm = await Application.Current!.MainPage!.DisplayAlert("Confirm Delete", $"Are you sure you want to delete {user.Name}?", "Yes", "No");
            if (!confirm) return;

            IsBusy = true;
            bool success = await ApiService.DeleteUserAsync(user.UserId);
            IsBusy = false;

            if (success)
            {
                await Application.Current!.MainPage!.DisplayAlert("Success", "User deleted successfully.", "OK");
                if (SelectedUser?.UserId == user.UserId)
                {
                    ClearForm();
                }
                await LoadUsers();
            }
            else
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "Failed to delete user.", "OK");
            }
        }

        [RelayCommand]
        private async Task ToggleStatus(UserDto user)
        {
            if (user == null) return;

            if (user.UserId == ApiService.UserId)
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "You cannot deactivate your own account.", "OK");
                return;
            }

            IsBusy = true;
            bool success = await ApiService.ToggleUserStatusAsync(user.UserId);
            IsBusy = false;

            if (success)
            {
                await LoadUsers();
            }
            else
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "Failed to toggle user status.", "OK");
            }
        }
    }
}
