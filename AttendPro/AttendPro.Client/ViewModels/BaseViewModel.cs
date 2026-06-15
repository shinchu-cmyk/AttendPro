using CommunityToolkit.Mvvm.ComponentModel;
using AttendPro.Client.Services;

namespace AttendPro.Client.ViewModels
{
    public partial class BaseViewModel : ObservableObject
    {
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsNotBusy))]
        private bool _isBusy;

        [ObservableProperty]
        private string _title = string.Empty;

        public bool IsNotBusy => !IsBusy;

        public ApiService ApiService { get; }

        public BaseViewModel(ApiService apiService)
        {
            ApiService = apiService;
        }
    }
}
