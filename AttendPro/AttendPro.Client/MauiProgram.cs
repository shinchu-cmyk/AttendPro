using AttendPro.Client.Services;
using AttendPro.Client.ViewModels;
using AttendPro.Client.Views;
using Microsoft.Extensions.Logging;

namespace AttendPro.Client
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // Register Services
            builder.Services.AddSingleton<ApiService>();
            builder.Services.AddSingleton<EmployeeShell>();
            builder.Services.AddSingleton<AdminShell>();

            // Register Auth Views & ViewModels
            builder.Services.AddTransient<LoginViewModel>();
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<RegisterViewModel>();
            builder.Services.AddTransient<RegisterPage>();

            // Register Employee Views & ViewModels
            builder.Services.AddTransient<EmployeeDashboardViewModel>();
            builder.Services.AddTransient<EmployeeDashboardPage>();
            builder.Services.AddTransient<CheckInViewModel>();
            builder.Services.AddTransient<CheckInPage>();
            builder.Services.AddTransient<LeaveViewModel>();
            builder.Services.AddTransient<LeavePage>();
            builder.Services.AddTransient<ProfileViewModel>();
            builder.Services.AddTransient<ProfilePage>();

            // Register Admin Views & ViewModels
            builder.Services.AddTransient<AdminDashboardViewModel>();
            builder.Services.AddTransient<AdminDashboardPage>();
            builder.Services.AddTransient<UserManagementViewModel>();
            builder.Services.AddTransient<UserManagementPage>();
            builder.Services.AddTransient<AttendanceMonitorViewModel>();
            builder.Services.AddTransient<AttendanceMonitorPage>();
            builder.Services.AddTransient<ReportsViewModel>();
            builder.Services.AddTransient<ReportsPage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
