using Microsoft.ML;

namespace ImageClassifier.App;

/// <summary>Modeli yükler ve görüntü tahmini yapar. Arayüzden bağımsızdır.</summary>
public sealed class ImageClassifierService : IDisposable
{
    private static readonly string[] SupportedExtensions = { ".jpg", ".jpeg", ".png" };

    private readonly PredictionEngine<ModelInput, ModelOutput> _engine;
    private readonly string[] _classes;

    public ImageClassifierService(string modelPath, string labelsPath)
    {
        if (!File.Exists(modelPath))
            throw new FileNotFoundException($"Model dosyası bulunamadı: {modelPath}");
        if (!File.Exists(labelsPath))
            throw new FileNotFoundException($"Etiket dosyası bulunamadı: {labelsPath}");

        _classes = File.ReadAllLines(labelsPath)
                       .Where(l => !string.IsNullOrWhiteSpace(l))
                       .ToArray();

        var mlContext = new MLContext();
        var model = mlContext.Model.Load(modelPath, out _);
        _engine = mlContext.Model.CreatePredictionEngine<ModelInput, ModelOutput>(model);
    }

    public IReadOnlyList<string> Classes => _classes;

    public static bool IsSupported(string path) =>
        SupportedExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    public PredictionResult Predict(string imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
            throw new FileNotFoundException("Görüntü dosyası bulunamadı.", imagePath);
        if (!IsSupported(imagePath))
            throw new NotSupportedException("Yalnızca .jpg, .jpeg ve .png dosyaları desteklenir.");

        byte[] bytes = File.ReadAllBytes(imagePath);

        // Bozuk/okunamayan görüntüleri modele vermeden yakala
        try
        {
            using var ms = new MemoryStream(bytes);
            using var _ = System.Drawing.Image.FromStream(ms);
        }
        catch (ArgumentException)
        {
            throw new InvalidDataException("Dosya geçerli bir görüntü değil veya bozuk.");
        }

        var output = _engine.Predict(new ModelInput { Image = bytes, ImagePath = imagePath });

        var scores = output.Score
            .Select((s, i) => new ClassScore(i < _classes.Length ? _classes[i] : $"sınıf {i}", s))
            .OrderByDescending(s => s.Score)
            .ToList();

        return new PredictionResult(imagePath, output.PredictedLabel, scores[0].Score, scores);
    }

    public void Dispose() => _engine.Dispose();
}