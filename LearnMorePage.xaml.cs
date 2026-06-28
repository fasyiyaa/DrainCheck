namespace DrainCheck.Pages;

public partial class LearnMorePage : ContentPage
{
    public LearnMorePage()
    {
        InitializeComponent();
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..", false);
    }
}