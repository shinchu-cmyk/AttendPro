using AttendPro.Client.ViewModels;
using Microsoft.Maui.Controls;

namespace AttendPro.Client.Views
{
    public partial class EmployeeDashboardPage : ContentPage
    {
        public EmployeeDashboardPage(EmployeeDashboardViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is EmployeeDashboardViewModel vm)
            {
                vm.LoadDashboardCommand.Execute(null);
            }
        }
    }
}
