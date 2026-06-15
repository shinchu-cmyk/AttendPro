using System;
using AttendPro.Client.Views;
using Microsoft.Maui.Controls;

namespace AttendPro.Client
{
    public partial class App : Application
    {
        public static IServiceProvider Services { get; private set; } = null!;

        public App(IServiceProvider services)
        {
            InitializeComponent();
            Services = services;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var loginPage = Services.GetRequiredService<LoginPage>();
            return new Window(new NavigationPage(loginPage));
        }
    }
}