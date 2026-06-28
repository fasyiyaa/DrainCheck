using ClosedXML.Excel;
using DrainCheck.Data;
using DrainCheck.Models;
using DrainCheck.Services;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace DrainCheck.Pages;

public partial class AdminDashboardPage : ContentPage
{
    private readonly AppDatabase database = new AppDatabase();
    private readonly KMeansClusteringService kMeansService = new KMeansClusteringService();

    public AdminDashboardPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await LoadSystemOverviewAsync();
        ResetMenuHighlight();

        AdminInfoLabel.Text =
            "Pilih menu Manage Sensors, Manage Users, atau Alert Settings untuk melihat ringkasan admin.";
    }

    private async Task LoadSystemOverviewAsync()
    {
        List<UserAccount> users = await database.GetAllUsersAsync();
        List<SensorLog> logs = await database.GetRecentSensorLogsAsync(500);

        DateTime today = DateTime.Today;

        int totalDrainagePoint = 1;
        int totalSensors = 4;
        int activeSensors = 4;

        int activeAlerts = logs
            .OrderByDescending(log => log.Timestamp)
            .Take(1)
            .Any(log => log.RiskScore >= 3) ? 1 : 0;

        int totalAlertsToday = logs
            .Count(log => log.Timestamp.Date == today && log.RiskScore >= 3);

        int totalUsers = users.Count;
        int userActive = totalUsers > 0 ? 1 : 0;

        TotalDrainagePointLabel.Text = totalDrainagePoint.ToString();
        TotalSensorLabel.Text = totalSensors.ToString();
        ActiveSensorLabel.Text = activeSensors.ToString();
        ActiveAlertsLabel.Text = activeAlerts.ToString();
        TotalAlertsTodayLabel.Text = totalAlertsToday.ToString();
        TotalUserLabel.Text = totalUsers.ToString();
        UserActiveLabel.Text = userActive.ToString();
    }

    private string GetExportFolderPath()
    {
        string exportFolder = @"E:\FASYA\KULIAH\Akademik\Tugas\Semester 2\TUBES ALPROG\DATA EXPORT DRAIN CHECK";

        if (!Directory.Exists(exportFolder))
        {
            Directory.CreateDirectory(exportFolder);
        }

        return exportFolder;
    }

    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        await LoadSystemOverviewAsync();

        AdminInfoLabel.Text =
            "System overview berhasil diperbarui dari database lokal DrainCheck.";
    }

    private void OnManageSensorsClicked(object sender, EventArgs e)
    {
        HighlightSelectedButton(ManageSensorsButton);

        AdminInfoLabel.Text =
            "Manage Sensors:\n\n" +
            "Sistem memiliki 4 sensor utama, yaitu Water Level, Flow Speed, Rain Intensity, dan Overflow Status.\n\n" +
            "Menu ini berfungsi sebagai panel monitoring awal untuk melihat kesiapan sensor pada sistem DrainCheck.";
    }

    private async void OnManageUsersClicked(object sender, EventArgs e)
    {
        HighlightSelectedButton(ManageUsersButton);

        List<UserAccount> users = await database.GetAllUsersAsync();

        AdminInfoLabel.Text =
            "Manage Users:\n\n" +
            $"Total akun yang sudah terdaftar di database SQLite lokal saat ini adalah {users.Count} user.\n\n" +
            "Data user berasal dari proses register aplikasi.";
    }

    private void OnAlertSettingsClicked(object sender, EventArgs e)
    {
        HighlightSelectedButton(AlertSettingsButton);

        AdminInfoLabel.Text =
            "Alert Settings:\n\n" +
            "SAFE: skor 0–2\n" +
            "WARNING: skor 3–5\n" +
            "HIGH RISK: skor 6–8\n" +
            "DANGER: skor 9–10\n\n" +
            "Pengaturan ini digunakan sebagai acuan awal dalam menentukan tingkat bahaya drainase.";
    }

    private void HighlightSelectedButton(Button selectedButton)
    {
        ResetMenuHighlight();

        selectedButton.BackgroundColor = Color.FromArgb("#123F6D");
        selectedButton.TextColor = Colors.White;
    }

    private void ResetMenuHighlight()
    {
        SetDefaultButtonStyle(ManageSensorsButton);
        SetDefaultButtonStyle(ManageUsersButton);
        SetDefaultButtonStyle(AlertSettingsButton);
    }

    private void SetDefaultButtonStyle(Button button)
    {
        button.BackgroundColor = Colors.White;
        button.TextColor = Color.FromArgb("#123F6D");
    }

    private async void OnExportExcelClicked(object sender, EventArgs e)
    {
        try
        {
            List<SensorLog> logs = await database.GetRecentSensorLogsAsync(500);

            if (logs.Count == 0)
            {
                await DisplayAlert("Export", "Belum ada data log sensor untuk diekspor.", "OK");
                return;
            }

            List<SensorLog> clusteredLogs = kMeansService.ClusterLogs(logs);

            string fileName = $"DrainCheck_Sensor_Log_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
            string filePath = Path.Combine(GetExportFolderPath(), fileName);

            using XLWorkbook workbook = new XLWorkbook();
            IXLWorksheet worksheet = workbook.Worksheets.Add("Sensor Log");

            worksheet.Cell(1, 1).Value = "No";
            worksheet.Cell(1, 2).Value = "Timestamp";
            worksheet.Cell(1, 3).Value = "Water Level (cm)";
            worksheet.Cell(1, 4).Value = "Flow Speed (m/s)";
            worksheet.Cell(1, 5).Value = "Rain Intensity";
            worksheet.Cell(1, 6).Value = "Overflow Status";
            worksheet.Cell(1, 7).Value = "Risk Score";
            worksheet.Cell(1, 8).Value = "Alarm Level";
            worksheet.Cell(1, 9).Value = "K-Means Cluster";

            var orderedLogs = clusteredLogs.OrderBy(log => log.Timestamp).ToList();

            for (int i = 0; i < orderedLogs.Count; i++)
            {
                SensorLog log = orderedLogs[i];

                worksheet.Cell(i + 2, 1).Value = i + 1;
                worksheet.Cell(i + 2, 2).Value = log.Timestamp.ToString("yyyy-MM-dd HH:mm:ss");
                worksheet.Cell(i + 2, 3).Value = log.WaterLevel;
                worksheet.Cell(i + 2, 4).Value = log.FlowSpeed;
                worksheet.Cell(i + 2, 5).Value = log.RainIntensity;
                worksheet.Cell(i + 2, 6).Value = log.OverflowStatus;
                worksheet.Cell(i + 2, 7).Value = log.RiskScore;
                worksheet.Cell(i + 2, 8).Value = log.AlarmLevel;
                worksheet.Cell(i + 2, 9).Value = log.ClusterName;
            }

            worksheet.Range("A1:I1").Style.Font.Bold = true;
            worksheet.Range("A1:I1").Style.Fill.BackgroundColor = XLColor.LightBlue;
            worksheet.Columns().AdjustToContents();

            workbook.SaveAs(filePath);

            await DisplayAlert("Export Success", $"File Excel berhasil disimpan di:\n{filePath}", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Export Error", ex.Message, "OK");
        }
    }

    private async void OnSaveImageClicked(object sender, EventArgs e)
    {
        try
        {
            List<UserAccount> users = await database.GetAllUsersAsync();
            List<SensorLog> logs = await database.GetRecentSensorLogsAsync(500);

            SensorLog? latestLog = logs
                .OrderByDescending(log => log.Timestamp)
                .FirstOrDefault();

            int totalAlertsToday = logs
                .Count(log => log.Timestamp.Date == DateTime.Today && log.RiskScore >= 3);

            string latestSensorText = latestLog == null
                ? "Latest Sensor Log: Belum ada log sensor."
                : $"Latest Sensor Log:\n" +
                  $"Water Level: {latestLog.WaterLevel:F0} cm\n" +
                  $"Flow Speed: {latestLog.FlowSpeed:F2} m/s\n" +
                  $"Rain Intensity: {latestLog.RainIntensity}\n" +
                  $"Overflow Status: {latestLog.OverflowStatus}\n" +
                  $"Risk Score: {latestLog.RiskScore}/10\n" +
                  $"Alarm Level: {latestLog.AlarmLevel}";

            string reportText =
                "DRAINCHECK ADMIN SYSTEM REPORT\n\n" +
                $"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n\n" +
                "SYSTEM OVERVIEW\n" +
                $"Total Drainage Point: {TotalDrainagePointLabel.Text}\n" +
                $"Total Sensors: {TotalSensorLabel.Text}\n" +
                $"Active Sensors: {ActiveSensorLabel.Text}\n" +
                $"Active Alerts: {ActiveAlertsLabel.Text}\n" +
                $"Total Alerts Today: {totalAlertsToday}\n" +
                $"Total Users: {users.Count}\n" +
                $"User Active: {UserActiveLabel.Text}\n\n" +
                latestSensorText + "\n\n" +
                "Export generated from DrainCheck Administrator Dashboard.";

            string fileName = $"DrainCheck_Admin_Report_{DateTime.Now:yyyyMMdd_HHmmss}.jpg";
            string filePath = Path.Combine(GetExportFolderPath(), fileName);

            using SkiaSharp.SKBitmap bitmap = new SkiaSharp.SKBitmap(1200, 1600);
            using SkiaSharp.SKCanvas canvas = new SkiaSharp.SKCanvas(bitmap);

            canvas.Clear(SkiaSharp.SKColors.White);

            using SkiaSharp.SKPaint titlePaint = new SkiaSharp.SKPaint
            {
                Color = SkiaSharp.SKColors.DarkBlue,
                TextSize = 42,
                IsAntialias = true,
                FakeBoldText = true
            };

            using SkiaSharp.SKPaint bodyPaint = new SkiaSharp.SKPaint
            {
                Color = SkiaSharp.SKColors.Black,
                TextSize = 28,
                IsAntialias = true
            };

            float y = 70;
            float left = 60;

            foreach (string line in reportText.Split('\n'))
            {
                SkiaSharp.SKPaint paint = line.Contains("DRAINCHECK") || line.Contains("SYSTEM OVERVIEW")
                    ? titlePaint
                    : bodyPaint;

                canvas.DrawText(line, left, y, paint);

                y += paint == titlePaint ? 58 : 38;

                if (y > 1540)
                {
                    break;
                }
            }

            using SkiaSharp.SKImage image = SkiaSharp.SKImage.FromBitmap(bitmap);
            using SkiaSharp.SKData data = image.Encode(SkiaSharp.SKEncodedImageFormat.Jpeg, 95);

            using FileStream stream = File.OpenWrite(filePath);
            data.SaveTo(stream);

            await DisplayAlert("Image Saved", $"Gambar report berhasil disimpan di:\n{filePath}", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Image Error", ex.Message, "OK");
        }
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//LandingPage", false);
    }
}