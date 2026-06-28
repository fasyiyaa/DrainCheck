using CommunityToolkit.Maui.Core;
using DrainCheck.Services;
using DrainCheck.Data;
using DrainCheck.Models;

namespace DrainCheck.Pages;

[QueryProperty(nameof(Mode), "mode")]
[QueryProperty(nameof(Role), "role")]
[QueryProperty(nameof(Username), "username")]
[QueryProperty(nameof(Password), "password")]
public partial class FaceVerificationPage : ContentPage
{
    public string Mode { get; set; } = "login";
    public string Role { get; set; } = "Drainage Officer";
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";

    private string capturedFacePath = "";

    public FaceVerificationPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        ConfigurePageMode();

        await Task.Delay(500);
        await StartCameraPreviewAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        try
        {
            Camera.StopCameraPreview();
        }
        catch
        {
            // Kalau preview belum aktif, abaikan.
        }
    }

    private void ConfigurePageMode()
    {
        StatusBannerLabel.IsVisible = false;
        ContinueButton.IsEnabled = false;
        ContinueButton.BackgroundColor = Color.FromArgb("#DDE7EF");

        if (Mode.Equals("register", StringComparison.OrdinalIgnoreCase))
        {
            CaptureButton.Text = "Simpan Data Wajah";
            ContinueButton.Text = "Lanjut";
            InfoLabel.Text = $"Pendaftaran data wajah untuk {Username}.";
        }
        else
        {
            CaptureButton.Text = "Verifikasi Wajah";
            ContinueButton.Text = "Masuk ke Dashboard";
            InfoLabel.Text = $"Verifikasi login untuk {Username}.";
        }
    }

    private async Task StartCameraPreviewAsync()
    {
        try
        {
            var permission = await Permissions.RequestAsync<Permissions.Camera>();

            if (permission != PermissionStatus.Granted)
            {
                InfoLabel.Text = "Camera permission belum diizinkan.";
                await DisplayAlert("Camera", "Izinkan akses kamera dulu ya agar face verification bisa berjalan.", "OK");
                return;
            }

            var cameras = await Camera.GetAvailableCameras(CancellationToken.None);

            if (cameras == null || cameras.Count == 0)
            {
                InfoLabel.Text = "Tidak ada kamera yang terdeteksi.";
                return;
            }

            Camera.SelectedCamera = cameras.FirstOrDefault();

            await Camera.StartCameraPreview(CancellationToken.None);

            InfoLabel.Text = "Camera is active. Please capture your face.";
        }
        catch (Exception ex)
        {
            InfoLabel.Text = "Camera preview sudah tampil, tapi start preview memberi warning.";

            if (!ex.Message.Contains("Unable to retrieve Handler"))
            {
                await DisplayAlert("Camera Error", ex.Message, "OK");
            }
        }
    }

    private async void OnCaptureClicked(object sender, EventArgs e)
    {
        try
        {
            CaptureButton.IsEnabled = false;
            ContinueButton.IsEnabled = false;
            InfoLabel.Text = "Processing face image...";

            await Camera.CaptureImage(CancellationToken.None);
        }
        catch (Exception ex)
        {
            CaptureButton.IsEnabled = true;
            InfoLabel.Text = "Capture gagal.";
            await DisplayAlert("Capture Error", ex.Message, "OK");
        }
    }

    private async void OnMediaCaptured(object sender, MediaCapturedEventArgs e)
    {
        try
        {
            string safeUsername = Username.Replace(" ", "_");

            foreach (char invalidChar in Path.GetInvalidFileNameChars())
            {
                safeUsername = safeUsername.Replace(invalidChar.ToString(), "");
            }

            string fileName = $"face_{safeUsername}_{DateTime.Now:yyyyMMdd_HHmmss_fff}.jpg";
            capturedFacePath = Path.Combine(FileSystem.AppDataDirectory, fileName);

            using (var fileStream = new FileStream(
                capturedFacePath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.Read))
            {
                if (e.Media.CanSeek)
                {
                    e.Media.Position = 0;
                }

                await e.Media.CopyToAsync(fileStream);
                await fileStream.FlushAsync();
            }

            // Kasih jeda kecil supaya file benar-benar selesai dilepas Windows
            await Task.Delay(150);

            if (Mode.Equals("register", StringComparison.OrdinalIgnoreCase))
            {
                await SaveRegisterDataAsync();
            }
            else
            {
                await CheckLoginFaceDataAsync();
            }
        }
        catch (Exception ex)
        {
            CaptureButton.IsEnabled = true;
            ContinueButton.IsEnabled = false;
            InfoLabel.Text = "Foto berhasil diambil, tapi gagal diproses.";
            await DisplayAlert("Face Error", ex.Message, "OK");
        }
    }

    private async void OnMediaCaptureFailed(object sender, MediaCaptureFailedEventArgs e)
    {
        CaptureButton.IsEnabled = true;
        ContinueButton.IsEnabled = false;
        InfoLabel.Text = "Face capture failed.";
        await DisplayAlert("Capture Failed", e.FailureReason, "OK");
    }

    private async Task SaveRegisterDataAsync()
    {
        try
        {
            var database = new AppDatabase();

            var existingUser = await database.GetUserByUsernameAsync(Username);

            if (existingUser != null)
            {
                StatusBannerLabel.Text = "⚠️ Username already exists!";
                StatusBannerLabel.IsVisible = true;

                InfoLabel.Text = "Username ini sudah terdaftar. Silakan kembali dan pakai username lain.";
                CaptureButton.IsEnabled = true;
                ContinueButton.IsEnabled = false;
                return;
            }

            var newUser = new UserAccount
            {
                Username = Username,
                Password = Password,
                Role = Role,
                FaceImagePath = capturedFacePath,
                CreatedAt = DateTime.Now
            };

            await database.SaveUserAsync(newUser);

            StatusBannerLabel.Text = "✅ Saved!";
            StatusBannerLabel.IsVisible = true;

            InfoLabel.Text = "Face data and account have been saved. Click Next to continue login.";
            CaptureButton.IsEnabled = true;
            ContinueButton.IsEnabled = true;
            ContinueButton.BackgroundColor = Colors.White;
        }
        catch (Exception ex)
        {
            CaptureButton.IsEnabled = true;
            ContinueButton.IsEnabled = false;
            InfoLabel.Text = "Gagal menyimpan akun ke database.";
            await DisplayAlert("Database Error", ex.Message, "OK");
        }
    }

    private async Task CheckLoginFaceDataAsync()
    {
        var database = new AppDatabase();
        var user = await database.GetUserByUsernameAsync(Username);

        if (user == null || string.IsNullOrWhiteSpace(user.FaceImagePath))
        {
            StatusBannerLabel.Text = "❌ Face data not found!";
            StatusBannerLabel.IsVisible = true;

            InfoLabel.Text = "Data wajah belum ditemukan di database. Silakan register dulu.";
            CaptureButton.IsEnabled = true;
            ContinueButton.IsEnabled = false;
            return;
        }

        var faceService = new FaceRecognitionService();
        double similarity = await faceService.CompareFaceImagesAsync(user.FaceImagePath, capturedFacePath);

        if (similarity >= 70)
        {
            StatusBannerLabel.Text = $"✅ Verified! {similarity:F2}%";
            StatusBannerLabel.IsVisible = true;

            InfoLabel.Text = "Face verified successfully. Click Go to Dashboard.";
            CaptureButton.IsEnabled = true;
            ContinueButton.IsEnabled = true;
            ContinueButton.BackgroundColor = Colors.White;
        }
        else
        {
            StatusBannerLabel.Text = $"❌ Not Verified! {similarity:F2}%";
            StatusBannerLabel.IsVisible = true;

            InfoLabel.Text = "Wajah tidak cocok dengan data register. Silakan coba ambil foto ulang.";
            CaptureButton.IsEnabled = true;
            ContinueButton.IsEnabled = false;
            ContinueButton.BackgroundColor = Color.FromArgb("#DDE7EF");
        }
    }

    private async void OnContinueClicked(object sender, EventArgs e)
    {
        if (Mode.Equals("register", StringComparison.OrdinalIgnoreCase))
        {
            await Shell.Current.GoToAsync(nameof(LoginPage), false);
            return;
        }

        if (Role.Equals("Administrator", StringComparison.OrdinalIgnoreCase))
        {
            await Shell.Current.GoToAsync(nameof(AdminDashboardPage), false);
        }
        else
        {
            await Shell.Current.GoToAsync(nameof(OfficerDashboardPage), false);
        }
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..", false);
    }
}