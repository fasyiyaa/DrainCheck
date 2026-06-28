using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;

namespace DrainCheck.Pages;

public partial class LandingPage : ContentPage
{
    public LandingPage()
    {
        InitializeComponent();
    }

    public async void OnLearnMoreClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(LearnMorePage), false);
    }

    public async void OnSignUpClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(LoginPage), false);
    }

    public async void OnCreatorTapped(object sender, TappedEventArgs e)
    {
        await Launcher.OpenAsync(new Uri("https://www.instagram.com/fasyaaurl?utm_source=ig_web_button_share_sheet&igsh=ZDNlZDc0MzIxNw=="));
    }
}