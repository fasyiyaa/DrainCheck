using DrainCheck.Models;

namespace DrainCheck.Services;

public class KMeansClusteringService
{
    private const int ClusterCount = 3;
    private const int MaxIterations = 30;

    public List<SensorLog> ClusterLogs(List<SensorLog> logs)
    {
        if (logs.Count == 0)
        {
            return logs;
        }

        double[][] data = logs
            .Select(log => NormalizeLog(log))
            .ToArray();

        double[][] centroids =
        {
            new[] { 0.15, 0.10, 0.00, 0.00 },
            new[] { 0.50, 0.45, 0.50, 0.35 },
            new[] { 0.90, 0.85, 1.00, 1.00 }
        };

        int[] assignments = new int[data.Length];

        for (int iteration = 0; iteration < MaxIterations; iteration++)
        {
            bool changed = false;

            for (int i = 0; i < data.Length; i++)
            {
                int nearestCluster = FindNearestCluster(data[i], centroids);

                if (assignments[i] != nearestCluster)
                {
                    assignments[i] = nearestCluster;
                    changed = true;
                }
            }

            centroids = RecalculateCentroids(data, assignments);

            if (!changed)
            {
                break;
            }
        }

        for (int i = 0; i < logs.Count; i++)
        {
            logs[i].ClusterId = assignments[i];
            logs[i].ClusterName = GetClusterName(assignments[i]);
        }

        return logs;
    }

    private double[] NormalizeLog(SensorLog log)
    {
        double water = Math.Clamp(log.WaterLevel / 110.0, 0, 1);
        double flowRisk = Math.Clamp(1.0 - log.FlowSpeed / 1.6, 0, 1);
        double rain = NormalizeRain(log.RainIntensity);
        double overflow = NormalizeOverflow(log.OverflowStatus);

        return new[] { water, flowRisk, rain, overflow };
    }

    private int FindNearestCluster(double[] point, double[][] centroids)
    {
        int nearestCluster = 0;
        double nearestDistance = double.MaxValue;

        for (int cluster = 0; cluster < centroids.Length; cluster++)
        {
            double distance = CalculateDistance(point, centroids[cluster]);

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestCluster = cluster;
            }
        }

        return nearestCluster;
    }

    private double CalculateDistance(double[] point, double[] centroid)
    {
        double sum = 0;

        for (int i = 0; i < point.Length; i++)
        {
            double difference = point[i] - centroid[i];
            sum += difference * difference;
        }

        return Math.Sqrt(sum);
    }

    private double[][] RecalculateCentroids(double[][] data, int[] assignments)
    {
        double[][] newCentroids = new double[ClusterCount][];

        for (int cluster = 0; cluster < ClusterCount; cluster++)
        {
            var clusterPoints = data
                .Where((point, index) => assignments[index] == cluster)
                .ToList();

            if (clusterPoints.Count == 0)
            {
                newCentroids[cluster] = cluster switch
                {
                    0 => new[] { 0.15, 0.10, 0.00, 0.00 },
                    1 => new[] { 0.50, 0.45, 0.50, 0.35 },
                    _ => new[] { 0.90, 0.85, 1.00, 1.00 }
                };

                continue;
            }

            newCentroids[cluster] = new double[data[0].Length];

            for (int feature = 0; feature < data[0].Length; feature++)
            {
                newCentroids[cluster][feature] =
                    clusterPoints.Average(point => point[feature]);
            }
        }

        return newCentroids;
    }

    private double NormalizeRain(string rainIntensity)
    {
        return rainIntensity switch
        {
            "Light" => 0.0,
            "Moderate" => 0.5,
            "Heavy" => 1.0,
            _ => 0.0
        };
    }

    private double NormalizeOverflow(string overflowStatus)
    {
        return overflowStatus switch
        {
            "Normal" => 0.0,
            "Warning" => 0.35,
            "Spill Risk" => 0.70,
            "Overflow Detected" => 1.0,
            _ => 0.0
        };
    }

    private string GetClusterName(int clusterId)
    {
        return clusterId switch
        {
            0 => "Cluster 0: Aman / Normal",
            1 => "Cluster 1: Rentan / Waspada",
            2 => "Cluster 2: Kritis / Bahaya",
            _ => "Unknown Cluster"
        };
    }
}