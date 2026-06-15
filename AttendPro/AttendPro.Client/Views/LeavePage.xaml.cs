using AttendPro.Client.ViewModels;
using Microsoft.Maui.Controls;

namespace AttendPro.Client.Views
{
    public partial class LeavePage : ContentPage
    {
        public LeavePage(LeaveViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is LeaveViewModel vm)
            {
                vm.LoadLeavesCommand.Execute(null);
            }
        }
    }
}
