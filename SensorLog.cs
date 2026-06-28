using SQLite;

namespace DrainCheck.Models;

public class SensorLog
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.Now;

    public double WaterLevel { get; set; }

    public double FlowSpeed { get; set; }

    public string RainIntensity { get; set; } = "";

    public string OverflowStatus { get; set; } = "";

    public int RiskScore { get; set; }

    public string AlarmLevel { get; set; } = "";

    public int ClusterId { get; set; } = -1;

    public string ClusterName { get; set; } = "";
}