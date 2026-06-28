namespace DrainCheck.Services;

public class NeuralNetworkService
{
    private const int InputCount = 4;
    private const int HiddenCount = 6;
    private const double LearningRate = 0.35;

    private readonly double[,] inputHiddenWeights = new double[InputCount, HiddenCount];
    private readonly double[] hiddenBiases = new double[HiddenCount];
    private readonly double[] hiddenOutputWeights = new double[HiddenCount];
    private double outputBias;

    private bool isTrained = false;

    public NeuralNetworkService()
    {
        InitializeWeights();
    }

    private void InitializeWeights()
    {
        Random random = new Random(42);

        for (int i = 0; i < InputCount; i++)
        {
            for (int j = 0; j < HiddenCount; j++)
            {
                inputHiddenWeights[i, j] = random.NextDouble() - 0.5;
            }
        }

        for (int j = 0; j < HiddenCount; j++)
        {
            hiddenBiases[j] = random.NextDouble() - 0.5;
            hiddenOutputWeights[j] = random.NextDouble() - 0.5;
        }

        outputBias = random.NextDouble() - 0.5;
    }

    public void TrainModel()
    {
        if (isTrained)
        {
            return;
        }

        var trainingData = BuildTrainingData();

        for (int epoch = 0; epoch < 2500; epoch++)
        {
            foreach (var data in trainingData)
            {
                TrainSingleData(data.Inputs, data.Target);
            }
        }

        isTrained = true;
    }

    public double PredictRisk(double waterLevel, double flowSpeed, string rainIntensity, string overflowStatus)
    {
        TrainModel();

        double[] inputs = NormalizeInputs(waterLevel, flowSpeed, rainIntensity, overflowStatus);
        double output = FeedForward(inputs).Output;

        return Math.Clamp(output * 100.0, 0, 100);
    }

    private void TrainSingleData(double[] inputs, double target)
    {
        var result = FeedForward(inputs);

        double output = result.Output;
        double[] hiddenOutputs = result.HiddenOutputs;

        double outputError = target - output;
        double outputDelta = outputError * SigmoidDerivative(output);

        double[] hiddenDeltas = new double[HiddenCount];

        for (int j = 0; j < HiddenCount; j++)
        {
            double hiddenError = outputDelta * hiddenOutputWeights[j];
            hiddenDeltas[j] = hiddenError * SigmoidDerivative(hiddenOutputs[j]);
        }

        for (int j = 0; j < HiddenCount; j++)
        {
            hiddenOutputWeights[j] += LearningRate * outputDelta * hiddenOutputs[j];
        }

        outputBias += LearningRate * outputDelta;

        for (int i = 0; i < InputCount; i++)
        {
            for (int j = 0; j < HiddenCount; j++)
            {
                inputHiddenWeights[i, j] += LearningRate * hiddenDeltas[j] * inputs[i];
            }
        }

        for (int j = 0; j < HiddenCount; j++)
        {
            hiddenBiases[j] += LearningRate * hiddenDeltas[j];
        }
    }

    private (double[] HiddenOutputs, double Output) FeedForward(double[] inputs)
    {
        double[] hiddenOutputs = new double[HiddenCount];

        for (int j = 0; j < HiddenCount; j++)
        {
            double sum = hiddenBiases[j];

            for (int i = 0; i < InputCount; i++)
            {
                sum += inputs[i] * inputHiddenWeights[i, j];
            }

            hiddenOutputs[j] = Sigmoid(sum);
        }

        double outputSum = outputBias;

        for (int j = 0; j < HiddenCount; j++)
        {
            outputSum += hiddenOutputs[j] * hiddenOutputWeights[j];
        }

        double output = Sigmoid(outputSum);

        return (hiddenOutputs, output);
    }

    private List<(double[] Inputs, double Target)> BuildTrainingData()
    {
        return new List<(double[] Inputs, double Target)>
        {
            (NormalizeInputs(20, 1.30, "Light", "Normal"), 0.10),
            (NormalizeInputs(28, 1.10, "Light", "Normal"), 0.15),
            (NormalizeInputs(35, 0.80, "Moderate", "Warning"), 0.35),
            (NormalizeInputs(50, 0.65, "Moderate", "Warning"), 0.45),
            (NormalizeInputs(58, 0.45, "Heavy", "Warning"), 0.55),
            (NormalizeInputs(65, 0.35, "Heavy", "Spill Risk"), 0.70),
            (NormalizeInputs(75, 0.30, "Heavy", "Spill Risk"), 0.78),
            (NormalizeInputs(85, 0.25, "Heavy", "Spill Risk"), 0.85),
            (NormalizeInputs(95, 0.20, "Heavy", "Overflow Detected"), 0.92),
            (NormalizeInputs(105, 0.15, "Heavy", "Overflow Detected"), 0.98),
            (NormalizeInputs(70, 1.20, "Light", "Warning"), 0.45),
            (NormalizeInputs(45, 0.25, "Light", "Warning"), 0.50)
        };
    }

    private double[] NormalizeInputs(double waterLevel, double flowSpeed, string rainIntensity, string overflowStatus)
    {
        double normalizedWaterLevel = Math.Clamp(waterLevel / 110.0, 0, 1);
        double normalizedFlowRisk = Math.Clamp(1.0 - flowSpeed / 1.6, 0, 1);
        double normalizedRain = NormalizeRainIntensity(rainIntensity);
        double normalizedOverflow = NormalizeOverflowStatus(overflowStatus);

        return new[]
        {
            normalizedWaterLevel,
            normalizedFlowRisk,
            normalizedRain,
            normalizedOverflow
        };
    }

    private double NormalizeRainIntensity(string rainIntensity)
    {
        return rainIntensity switch
        {
            "Light" => 0.0,
            "Moderate" => 0.5,
            "Heavy" => 1.0,
            _ => 0.0
        };
    }

    private double NormalizeOverflowStatus(string overflowStatus)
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

    private double Sigmoid(double value)
    {
        return 1.0 / (1.0 + Math.Exp(-value));
    }

    private double SigmoidDerivative(double sigmoidOutput)
    {
        return sigmoidOutput * (1.0 - sigmoidOutput);
    }
}