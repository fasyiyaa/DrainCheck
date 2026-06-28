using DrainCheck.Pages;

namespace DrainCheck;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        Routing.RegisterRoute(nameof(LearnMorePage), typeof(LearnMorePage));
        Routing.RegisterRoute(nameof(LoginPage), typeof(LoginPage));
        Routing.RegisterRoute(nameof(RegisterPage), typeof(RegisterPage));
        Routing.RegisterRoute(nameof(FaceVerificationPage), typeof(FaceVerificationPage));
        Routing.RegisterRoute(nameof(OfficerDashboardPage), typeof(OfficerDashboardPage));
        Routing.RegisterRoute(nameof(AdminDashboardPage), typeof(AdminDashboardPage));
    }
}