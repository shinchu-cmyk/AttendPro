using AttendPro.Client.ViewModels;
using Microsoft.Maui.Controls;

namespace AttendPro.Client.Views
{
    public partial class RegisterPage : ContentPage
    {
        public RegisterPage(RegisterViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }
    }
}
