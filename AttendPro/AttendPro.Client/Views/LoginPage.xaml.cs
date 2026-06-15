using AttendPro.Client.ViewModels;
using Microsoft.Maui.Controls;

namespace AttendPro.Client.Views
{
    public partial class LoginPage : ContentPage
    {
        public LoginPage(LoginViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }
    }
}
