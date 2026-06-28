namespace DrainCheck.Pages;

public partial class RegisterPage : ContentPage
{
    private string selectedRole = "Drainage Officer";

    public RegisterPage()
    {
        InitializeComponent();
        UpdateRoleButtonStyle();
    }

    private void OnOfficerRoleClicked(object sender, EventArgs e)
    {
        selectedRole = "Drainage Officer";
        UpdateRoleButtonStyle();
    }

    private void OnAdminRoleClicked(object sender, EventArgs e)
    {
        selectedRole = "Administrator";
        UpdateRoleButtonStyle();
    }

    private void UpdateRoleButtonStyle()
    {
        if (selectedRole == "Drainage Officer")
        {
            OfficerRoleButton.BackgroundColor = Colors.White;
            OfficerRoleButton.TextColor = Color.FromArgb("#14324A");

            AdminRoleButton.BackgroundColor = Color.FromArgb("#99B7C5D6");
            AdminRoleButton.TextColor = Colors.White;
        }
        else
        {
            OfficerRoleButton.BackgroundColor = Color.FromArgb("#99B7C5D6");
            OfficerRoleButton.TextColor = Colors.White;

            AdminRoleButton.BackgroundColor = Colors.White;
            AdminRoleButton.TextColor = Color.FromArgb("#14324A");
        }
    }

    private async void OnFaceVerificationClicked(object sender, EventArgs e)
    {
        string username = UsernameEntry.Text?.Trim() ?? "";
        string password = PasswordEntry.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            await DisplayAlert("Register", "Username dan password harus diisi dulu ya.", "OK");
            return;
        }

        await Shell.Current.GoToAsync(
            $"{nameof(FaceVerificationPage)}?mode=register&role={Uri.EscapeDataString(selectedRole)}&username={Uri.EscapeDataString(username)}&password={Uri.EscapeDataString(password)}", false);
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..", false);
    }
}