using AttendPro.Client.ViewModels;
using Microsoft.Maui.Controls;

namespace AttendPro.Client.Views
{
    public partial class AdminDashboardPage : ContentPage
    {
        public AdminDashboardPage(AdminDashboardViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is AdminDashboardViewModel vm)
            {
                vm.LoadDashboardCommand.Execute(null);
            }
        }
    }
}
