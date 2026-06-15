using AttendPro.Client.ViewModels;
using Microsoft.Maui.Controls;

namespace AttendPro.Client.Views
{
    public partial class UserManagementPage : ContentPage
    {
        public UserManagementPage(UserManagementViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is UserManagementViewModel vm)
            {
                vm.LoadUsersCommand.Execute(null);
            }
        }
    }
}
