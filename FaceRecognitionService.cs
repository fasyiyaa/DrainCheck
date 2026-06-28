using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Structure;
using Microsoft.Maui.Storage;
using DrawingRectangle = System.Drawing.Rectangle;
using DrawingSize = System.Drawing.Size;

namespace DrainCheck.Services;

public class FaceRecognitionService
{
    private readonly string cascadePath;

    public FaceRecognitionService()
    {
        cascadePath = Path.Combine(
            FileSystem.AppDataDirectory,
            "haarcascade_frontalface_default.xml");
    }

    public async Task PrepareCascadeFileAsync()
    {
        if (File.Exists(cascadePath))
        {
            return;
        }

        using Stream inputStream = await FileSystem.OpenAppPackageFileAsync(
            "Cascades/haarcascade_frontalface_default.xml");

        using FileStream outputStream = File.Create(cascadePath);

        await inputStream.CopyToAsync(outputStream);
    }

    public async Task<double> CompareFaceImagesAsync(string registeredFacePath, string loginFacePath)
    {
        await PrepareCascadeFileAsync();

        if (string.IsNullOrWhiteSpace(registeredFacePath) ||
            string.IsNullOrWhiteSpace(loginFacePath) ||
            !File.Exists(registeredFacePath) ||
            !File.Exists(loginFacePath))
        {
            return 0;
        }

        using Mat registeredImage = CvInvoke.Imread(registeredFacePath, ImreadModes.Grayscale);
        using Mat loginImage = CvInvoke.Imread(loginFacePath, ImreadModes.Grayscale);

        if (registeredImage.IsEmpty || loginImage.IsEmpty)
        {
            return 0;
        }

        using Mat registeredFace = DetectAndCropFace(registeredImage);
        using Mat loginFace = DetectAndCropFace(loginImage);

        if (registeredFace.IsEmpty || loginFace.IsEmpty)
        {
            return 0;
        }

        using Mat registeredResized = new();
        using Mat loginResized = new();

        DrawingSize targetSize = new DrawingSize(200, 200);

        CvInvoke.Resize(registeredFace, registeredResized, targetSize);
        CvInvoke.Resize(loginFace, loginResized, targetSize);

        CvInvoke.EqualizeHist(registeredResized, registeredResized);
        CvInvoke.EqualizeHist(loginResized, loginResized);

        using Mat differenceImage = new();

        CvInvoke.AbsDiff(registeredResized, loginResized, differenceImage);

        MCvScalar meanDifference = CvInvoke.Mean(differenceImage);

        double averageDifference = meanDifference.V0;

        double similarity = (1.0 - averageDifference / 255.0) * 100.0;

        similarity = Math.Clamp(similarity, 0, 100);

        return similarity;
    }

    private Mat DetectAndCropFace(Mat grayImage)
    {
        using Mat equalizedImage = new();

        CvInvoke.EqualizeHist(grayImage, equalizedImage);

        using CascadeClassifier faceCascade = new CascadeClassifier(cascadePath);

        DrawingRectangle[] faces = faceCascade.DetectMultiScale(
            equalizedImage,
            scaleFactor: 1.1,
            minNeighbors: 5,
            minSize: new DrawingSize(80, 80));

        if (faces.Length == 0)
        {
            return new Mat();
        }

        DrawingRectangle biggestFace = faces
            .OrderByDescending(face => face.Width * face.Height)
            .First();

        Mat faceRegion = new Mat(equalizedImage, biggestFace);

        return faceRegion.Clone();
    }
}