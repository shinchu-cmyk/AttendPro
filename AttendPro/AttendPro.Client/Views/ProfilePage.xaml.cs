using AttendPro.Client.ViewModels;
using Microsoft.Maui.Controls;

namespace AttendPro.Client.Views
{
    public partial class ProfilePage : ContentPage
    {
        public ProfilePage(ProfileViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is ProfileViewModel vm)
            {
                vm.LoadProfileCommand.Execute(null);
            }
        }
    }
}
