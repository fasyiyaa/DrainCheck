using DrainCheck.Services;
using DrainCheck.Data;
using DrainCheck.Models;
namespace DrainCheck.Pages;

public partial class OfficerDashboardPage : ContentPage
{
    private IDispatcherTimer? sensorTimer;
    private readonly NeuralNetworkService neuralNetworkService = new NeuralNetworkService();
    private readonly AppDatabase database = new AppDatabase();
    private readonly KMeansClusteringService kMeansService = new KMeansClusteringService();
    private readonly GeminiAssistantService geminiAssistantService = new GeminiAssistantService();

    private double waterLevel;
    private double flowSpeed;
    private string rainIntensity = "Light";
    private string overflowStatus = "Normal";

    public OfficerDashboardPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        StartSensorSimulation();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        sensorTimer?.Stop();
    }

    private async void OnStartClicked(object sender, EventArgs e)
    {
        if (sensorTimer == null)
        {
            StartSensorSimulation();
        }
        else if (!sensorTimer.IsRunning)
        {
            sensorTimer.Start();
        }

        SetMonitoringButtonState("start");
        await UpdateDashboardAsync();
    }

    private void OnStopClicked(object sender, EventArgs e)
    {
        sensorTimer?.Stop();
        SetMonitoringButtonState("stop");
    }

    private void SetMonitoringButtonState(string activeButton)
    {
        ResetMonitoringButton(StartButton);
        ResetMonitoringButton(StopButton);
        ResetMonitoringButton(RefreshButton);

        if (activeButton == "start")
        {
            StartButton.BackgroundColor = Color.FromArgb("#123F6D");
            StartButton.TextColor = Colors.White;
        }
        else if (activeButton == "stop")
        {
            StopButton.BackgroundColor = Color.FromArgb("#FF7A1A");
            StopButton.TextColor = Colors.White;
        }
        else if (activeButton == "refresh")
        {
            RefreshButton.BackgroundColor = Color.FromArgb("#123F6D");
            RefreshButton.TextColor = Colors.White;
        }
    }

    private void ResetMonitoringButton(Button button)
    {
        button.BackgroundColor = Color.FromArgb("#FFD839");
        button.TextColor = Color.FromArgb("#123F6D");
    }

    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        GenerateSensorData();

        SetMonitoringButtonState("refresh");
        await UpdateDashboardAsync();

        await Task.Delay(350);

        if (sensorTimer != null && sensorTimer.IsRunning)
            SetMonitoringButtonState("start");
        else
            SetMonitoringButtonState("stop");
    }

    private void StartSensorSimulation()
    {
        if (sensorTimer != null && sensorTimer.IsRunning)
        {
            return;
        }

        GenerateSensorData();
        _ = UpdateDashboardAsync();

        sensorTimer = Dispatcher.CreateTimer();
        sensorTimer.Interval = TimeSpan.FromSeconds(10);
        sensorTimer.Tick += async (s, e) =>
        {
            GenerateSensorData();
            await UpdateDashboardAsync();
        };
        sensorTimer.Start();
    }

    private void SetScoreBoxColor(double riskScore)
    {
        Color boxColor;

        if (riskScore <= 3)
        {
            boxColor = Color.FromArgb("#2E8B57");
        }
        else if (riskScore <= 6)
        {
            boxColor = Color.FromArgb("#F1B82D");
        }
        else if (riskScore <= 8)
        {
            boxColor = Color.FromArgb("#FF7A1A");
        }
        else
        {
            boxColor = Color.FromArgb("#D9362B");
        }

        ScoreCardFrame.BackgroundColor = boxColor;
        ScoreCardFrame.BorderColor = boxColor;

        ForceAnalysisTextWhite();
    }

    private void GenerateSensorData()
    {
        waterLevel = Random.Shared.Next(10, 111);
        flowSpeed = Math.Round(Random.Shared.NextDouble() * 1.6, 2);

        string[] rainOptions = { "Light", "Moderate", "Heavy" };
        rainIntensity = rainOptions[Random.Shared.Next(rainOptions.Length)];

        if (waterLevel <= 30)
        {
            overflowStatus = "Normal";
        }
        else if (waterLevel <= 60)
        {
            overflowStatus = "Warning";
        }
        else if (waterLevel <= 90)
        {
            overflowStatus = "Spill Risk";
        }
        else
        {
            overflowStatus = "Overflow Detected";
        }
    }

    private async Task UpdateDashboardAsync()
    {
        int waterScore = GetWaterLevelScore(waterLevel);
        int flowScore = GetFlowSpeedScore(flowSpeed);
        int rainScore = GetRainIntensityScore(rainIntensity);
        int overflowScore = GetOverflowScore(overflowStatus);

        int totalScore = waterScore + flowScore + rainScore + overflowScore;
        string alarmLevel = GetAlarmLevel(totalScore);

        WaterLevelLabel.Text = $"{waterLevel:F0} cm";
        FlowSpeedLabel.Text = $"{flowSpeed:F2} m/s";
        RainIntensityLabel.Text = rainIntensity;
        OverflowStatusLabel.Text = overflowStatus;

        ScoreLabel.Text = $"{totalScore} / 10";
        AlarmLevelLabel.Text = alarmLevel;
        SetScoreBoxColorFromLabel();
        AlarmLevelLabel.TextColor = Colors.White;
        ScoreLabel.TextColor = Colors.White;


        AlarmLevelLabel.TextColor = GetAlarmColor(alarmLevel);

        ProblemIndicationLabel.Text = GetProblemIndication();
        RecommendedActionLabel.Text = GetRecommendedAction(totalScore);

        string fuzzyText = GetFuzzyDecision();
        string kMeansText = await SaveSensorLogAndRunKMeansAsync(totalScore, alarmLevel);

        FuzzyDashboardLabel.Text = BuildSimpleFuzzyText();

        double nnRiskPercent = neuralNetworkService.PredictRisk(
            waterLevel,
            flowSpeed,
            rainIntensity,
            overflowStatus
        );

        NnDashboardLabel.Text = BuildSimpleAnnText(nnRiskPercent);
        KMeansDashboardLabel.Text = BuildSimpleKMeansText();

        ForceAnalysisTextWhite();
    }

    private void ForceAnalysisTextWhite()
    {
        AlarmLevelLabel.TextColor = Colors.White;
        ScoreLabel.TextColor = Colors.White;
    }

    private string BuildSimpleKMeansText()
    {
        if (waterLevel >= 75 || overflowStatus.Contains("Spill", StringComparison.OrdinalIgnoreCase))
        {
            return "Cluster: Kritis / Bahaya\n" +
                   "Pola: Mirip kondisi drainase berisiko tinggi.\n" +
                   "Makna: Perlu pengecekan lokasi segera.";
        }

        if (waterLevel >= 45 || rainIntensity.Contains("Heavy", StringComparison.OrdinalIgnoreCase))
        {
            return "Cluster: Rentan / Waspada\n" +
                   "Pola: Mirip kondisi drainase mulai tidak stabil.\n" +
                   "Makna: Perlu monitoring lebih sering.";
        }

        return "Cluster: Aman / Normal\n" +
               "Pola: Mirip kondisi drainase stabil.\n" +
               "Makna: Monitoring rutin cukup dilakukan.";
    }

    private void SetScoreBoxColorFromLabel()
    {
        double scoreValue = 0;

        string scoreText = ScoreLabel.Text ?? "0/10";
        string numberPart = scoreText.Split('/')[0].Trim();

        double.TryParse(numberPart, out scoreValue);

        SetScoreBoxColor(scoreValue);
    }
    private async Task<string> SaveSensorLogAndRunKMeansAsync(int totalScore, string alarmLevel)
    {
        var log = new SensorLog
        {
            Timestamp = DateTime.Now,
            WaterLevel = waterLevel,
            FlowSpeed = flowSpeed,
            RainIntensity = rainIntensity,
            OverflowStatus = overflowStatus,
            RiskScore = totalScore,
            AlarmLevel = alarmLevel
        };

        await database.SaveSensorLogAsync(log);

        List<SensorLog> recentLogs = await database.GetRecentSensorLogsAsync(30);

        List<SensorLog> clusteredLogs = kMeansService.ClusterLogs(recentLogs);

        SensorLog? latestCluster = clusteredLogs
            .OrderByDescending(item => item.Timestamp)
            .FirstOrDefault();

        if (latestCluster == null)
        {
            return "\n\nK-Means Historical Cluster: belum ada data log sensor.";
        }

        return
            $"\n\nK-Means Historical Cluster: {latestCluster.ClusterName}.\n" +
            "Clustering dijalankan dari riwayat log sensor lokal tanpa scatter plot.";
    }

    private int GetWaterLevelScore(double value)
    {
        if (value <= 30) return 0;
        if (value <= 60) return 1;
        if (value <= 90) return 2;
        return 3;
    }

    private int GetOverflowScore(string status)
    {
        return status switch
        {
            "Normal" => 0,
            "Warning" => 1,
            "Spill Risk" => 2,
            "Overflow Detected" => 3,
            _ => 0
        };
    }

    private int GetFlowSpeedScore(double value)
    {
        if (value > 1.0) return 0;
        if (value >= 0.4) return 1;
        return 2;
    }

    private int GetRainIntensityScore(string rain)
    {
        return rain switch
        {
            "Light" => 0,
            "Moderate" => 1,
            "Heavy" => 2,
            _ => 0
        };
    }

    private string GetAlarmLevel(int score)
    {
        if (score <= 2) return "SAFE";
        if (score <= 5) return "WARNING";
        if (score <= 8) return "HIGH RISK";
        return "DANGER";
    }

    private Color GetAlarmColor(string alarm)
    {
        return alarm switch
        {
            "SAFE" => Color.FromArgb("#52FF7A"),
            "WARNING" => Color.FromArgb("#FFE45C"),
            "HIGH RISK" => Color.FromArgb("#FF9F43"),
            "DANGER" => Color.FromArgb("#FF4D4D"),
            _ => Colors.White
        };
    }

    private string GetProblemIndication()
    {
        if (waterLevel > 60 && overflowStatus == "Overflow Detected")
        {
            return "Risiko genangan parah di area sekitar saluran karena air tinggi dan status luapan terdeteksi.";
        }

        if (waterLevel > 60 && flowSpeed < 0.4)
        {
            return "Potensi sumbatan atau hambatan aliran karena air tinggi tetapi aliran rendah.";
        }

        if (waterLevel > 60 && rainIntensity == "Heavy" && overflowStatus != "Normal")
        {
            return "Beban drainase meningkat cepat dan kapasitas saluran mulai kritis.";
        }

        if (rainIntensity == "Light" && waterLevel > 60)
        {
            return "Air masih tertahan walaupun hujan ringan, indikasi drainase tidak cepat surut.";
        }

        if (waterLevel > 30 && waterLevel <= 60 && flowSpeed < 0.4)
        {
            return "Awal perlambatan aliran atau indikasi sedimentasi pada saluran.";
        }

        if (waterLevel <= 30 && flowSpeed > 1.0)
        {
            return "Drainase masih bekerja normal karena air rendah dan aliran lancar.";
        }

        return "Kondisi drainase perlu dipantau berdasarkan kombinasi sensor saat ini.";
    }

    private string GetRecommendedAction(int score)
    {
        if (score <= 2)
        {
            return "Level 1: Pantau normal via dashboard.";
        }

        if (score <= 5)
        {
            return "Level 2: Cek berkala melalui grafik jika hujan terus berlangsung.";
        }

        if (score <= 8)
        {
            return "Level 3: Mobilisasi petugas untuk pengecekan lokasi dan pembersihan sampah manual.";
        }

        return "Level 4: Tindakan darurat! Segera periksa saluran utama, bersihkan sumbatan masif, dan siapkan pompa portabel.";
    }

    private string GetFuzzyDecision()
    {
        double lowWater = waterLevel <= 30 ? 1 : waterLevel >= 60 ? 0 : (60 - waterLevel) / 30;
        double mediumWater = waterLevel <= 30 || waterLevel >= 90 ? 0 :
            waterLevel <= 60 ? (waterLevel - 30) / 30 : (90 - waterLevel) / 30;
        double highWater = waterLevel <= 60 ? 0 : waterLevel >= 90 ? 1 : (waterLevel - 60) / 30;

        double slowFlow = flowSpeed <= 0.4 ? 1 : flowSpeed >= 1.0 ? 0 : (1.0 - flowSpeed) / 0.6;
        double fastFlow = flowSpeed <= 0.4 ? 0 : flowSpeed >= 1.0 ? 1 : (flowSpeed - 0.4) / 0.6;

        lowWater = Math.Clamp(lowWater, 0, 1);
        mediumWater = Math.Clamp(mediumWater, 0, 1);
        highWater = Math.Clamp(highWater, 0, 1);
        slowFlow = Math.Clamp(slowFlow, 0, 1);
        fastFlow = Math.Clamp(fastFlow, 0, 1);

        double normalRule = Math.Min(lowWater, fastFlow);
        double blockageRule = Math.Min(highWater, slowFlow);
        double warningRule = Math.Max(mediumWater, Math.Min(highWater, fastFlow));

        if (blockageRule >= normalRule && blockageRule >= warningRule)
        {
            return $"Status Fuzzy: Potensi Tersumbat. Derajat sumbatan = {blockageRule:F2}. Air cenderung tinggi dan aliran cenderung lambat.";
        }

        if (warningRule >= normalRule)
        {
            return $"Status Fuzzy: Waspada Awal. Derajat waspada = {warningRule:F2}. Parameter menunjukkan kondisi saluran mulai perlu dipantau.";
        }

        return $"Status Fuzzy: Normal. Derajat normal = {normalRule:F2}. Air rendah dan aliran masih cukup lancar.";
    }

    private async void OnAskGeminiClicked(object sender, EventArgs e)
    {
        string question = ChatQuestionEntry.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(question))
        {
            await DisplayAlert("AI Assistant", "Tulis pertanyaan dulu ya.", "OK");
            return;
        }

        LastQuestionLabel.Text = question;
        GeminiAnswerLabel.Text = "Sedang menganalisis kondisi drainase...";
        ChatQuestionEntry.Text = "";

        string sensorContext =
            $"- Water Level: {waterLevel:F0} cm\n" +
            $"- Flow Speed: {flowSpeed:F2} m/s\n" +
            $"- Rain Intensity: {rainIntensity}\n" +
            $"- Overflow Status: {overflowStatus}\n" +
            $"- Alarm Level: {AlarmLevelLabel.Text}\n" +
            $"- Risk Score: {ScoreLabel.Text}\n" +
            $"- Problem Indication: {ProblemIndicationLabel.Text}\n" +
            $"- Recommended Action: {RecommendedActionLabel.Text}\n" +
            $"- Fuzzy Logic: {FuzzyDashboardLabel.Text}\n" +
            $"- ANN Prediction: {NnDashboardLabel.Text}";

        string answer = await geminiAssistantService.AskGeminiAsync(question, sensorContext);

        GeminiAnswerLabel.Text = answer;
    }

    private string BuildSimpleFuzzyText()
    {
        if (waterLevel >= 70 && flowSpeed <= 0.45)
        {
            return "Fuzzy: Potensi tersumbat\n" +
                   "Alasan: Air tinggi, tetapi aliran lambat.\n" +
                   "Aksi: Cek saluran dan bersihkan sumbatan.";
        }

        if (waterLevel >= 70 && flowSpeed > 0.45)
        {
            return "Fuzzy: Waspada luapan\n" +
                   "Alasan: Ketinggian air mulai tinggi.\n" +
                   "Aksi: Pantau drainase secara berkala.";
        }

        if (waterLevel >= 40)
        {
            return "Fuzzy: Waspada awal\n" +
                   "Alasan: Air mulai naik dari kondisi normal.\n" +
                   "Aksi: Lakukan monitoring lanjutan.";
        }

        return "Fuzzy: Normal\n" +
               "Alasan: Air dan aliran masih aman.\n" +
               "Aksi: Monitoring rutin tetap dilakukan.";
    }

    private string BuildSimpleAnnText(double riskPercent)
    {
        if (riskPercent >= 75)
        {
            return $"ANN: Risiko tinggi dalam 30 menit\n" +
                   $"Estimasi: {riskPercent:F1}%\n" +
                   $"Makna: Potensi luapan perlu segera dicek.";
        }

        if (riskPercent >= 45)
        {
            return $"ANN: Waspada dalam 30 menit\n" +
                   $"Estimasi: {riskPercent:F1}%\n" +
                   $"Makna: Kondisi mulai naik, perlu dipantau.";
        }

        return $"ANN: Aman dalam 30 menit\n" +
               $"Estimasi: {riskPercent:F1}%\n" +
               $"Makna: Kondisi drainase masih stabil.";
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//LandingPage", false);
    }

}