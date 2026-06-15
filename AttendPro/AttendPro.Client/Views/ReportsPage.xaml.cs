using AttendPro.Client.ViewModels;
using Microsoft.Maui.Controls;

namespace AttendPro.Client.Views
{
    public partial class ReportsPage : ContentPage
    {
        public ReportsPage(ReportsViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }
    }
}
