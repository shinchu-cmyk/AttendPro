using AttendPro.Client.ViewModels;
using Microsoft.Maui.Controls;

namespace AttendPro.Client.Views
{
    public partial class CheckInPage : ContentPage
    {
        public CheckInPage(CheckInViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is CheckInViewModel vm)
            {
                vm.LoadStatusCommand.Execute(null);
            }
        }
    }
}
