using AttendPro.Client.ViewModels;
using Microsoft.Maui.Controls;

namespace AttendPro.Client.Views
{
    public partial class AttendanceMonitorPage : ContentPage
    {
        public AttendanceMonitorPage(AttendanceMonitorViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is AttendanceMonitorViewModel vm)
            {
                vm.SearchAttendanceCommand.Execute(null);
            }
        }
    }
}
