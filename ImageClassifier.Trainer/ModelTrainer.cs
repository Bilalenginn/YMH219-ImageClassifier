using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Vision;
using static Microsoft.ML.DataOperationsCatalog;

namespace ImageClassifier.Trainer;

// Test kümesinde gerçek ve tahmin edilen etiketi okumak için
public class EvaluationRow
{
    public string Label { get; set; } = "";
    public string PredictedLabel { get; set; } = "";
}

public class ModelTrainer
{
    private const string ModelFileName = "model.zip";
    private const string LabelsFileName = "labels.txt";

    private readonly MLContext mlContext = new MLContext(seed: 1);

    public void Train(string datasetDir, string outputDir, int maxImagesPerClass)
    {
        // 1) Veriyi yükle: her alt klasör bir sınıf
        List<ImageData> images = DatasetLoader.Load(datasetDir, maxImagesPerClass);
        PrintDatasetSummary(images);

        // 2) Karıştır ve ön işleme kur: etiket -> anahtar (sayı), dosya yolu -> bayt dizisi
        IDataView imageData = mlContext.Data.LoadFromEnumerable(images);
        IDataView shuffledData = mlContext.Data.ShuffleRows(imageData);

        var preprocessingPipeline = mlContext.Transforms.Conversion.MapValueToKey(
                inputColumnName: "Label",
                outputColumnName: "LabelAsKey")
            .Append(mlContext.Transforms.LoadRawImageBytes(
                outputColumnName: "Image",
                imageFolder: datasetDir,
                inputColumnName: "ImagePath"));

        IDataView preProcessedData = preprocessingPipeline
            .Fit(shuffledData)
            .Transform(shuffledData);

        // Tahmin skorları bu sırayla gelir; uygulama etiketleri bu dosyadan okuyacak
        string[] classNames = ReadClassNames(preProcessedData);

        // 3) %70 eğitim, %15 doğrulama, %15 test
        TrainTestData trainSplit = mlContext.Data.TrainTestSplit(data: preProcessedData, testFraction: 0.3);
        TrainTestData validationTestSplit = mlContext.Data.TrainTestSplit(trainSplit.TestSet, testFraction: 0.5);

        IDataView trainSet = trainSplit.TrainSet;
        IDataView validationSet = validationTestSplit.TrainSet;
        IDataView testSet = validationTestSplit.TestSet;

        // 4) Transfer öğrenme: önceden eğitilmiş MobileNetV2 üzerine kendi sınıflarımızı eğitiyoruz
        var classifierOptions = new ImageClassificationTrainer.Options()
        {
            FeatureColumnName = "Image",
            LabelColumnName = "LabelAsKey",
            ValidationSet = validationSet,
            Arch = ImageClassificationTrainer.Architecture.MobilenetV2,
            MetricsCallback = metrics => Console.WriteLine(metrics),
            TestOnTrainSet = false,
            ReuseTrainSetBottleneckCachedValues = true,
            ReuseValidationSetBottleneckCachedValues = true
        };

        var trainingPipeline = mlContext.MulticlassClassification.Trainers.ImageClassification(classifierOptions)
            .Append(mlContext.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

        Console.WriteLine("Eğitim başlıyor (ilk çalıştırmada hazır model indirilir, birkaç dakika sürebilir)...");
        ITransformer trainedModel = trainingPipeline.Fit(trainSet);

        // 5) Test kümesinde doğruluğu ölç
        Evaluate(trainedModel, testSet);

        // 6) Modeli ve sınıf adlarını kaydet
        Directory.CreateDirectory(outputDir);
        string modelPath = Path.Combine(outputDir, ModelFileName);
        mlContext.Model.Save(trainedModel, trainSet.Schema, modelPath);
        File.WriteAllLines(Path.Combine(outputDir, LabelsFileName), classNames);

        double sizeMb = new FileInfo(modelPath).Length / (1024.0 * 1024.0);
        Console.WriteLine();
        Console.WriteLine($"Model kaydedildi: {modelPath} ({sizeMb:0.0} MB)");
        Console.WriteLine($"Sınıflar: {string.Join(", ", classNames)}");
    }

    private static void PrintDatasetSummary(List<ImageData> images)
    {
        if (images.Select(i => i.Label).Distinct().Count() < 2)
            throw new InvalidOperationException("Eğitim için en az iki sınıf (alt klasör) gerekir.");

        Console.WriteLine($"Toplam {images.Count} görüntü yüklendi:");
        foreach (var group in images.GroupBy(i => i.Label))
            Console.WriteLine($"  {group.Key,-12} {group.Count()} görüntü");
        Console.WriteLine();
    }

    // Anahtar (sayı) -> sınıf adı eşlemesinin sırasını okur
    private static string[] ReadClassNames(IDataView data)
    {
        VBuffer<ReadOnlyMemory<char>> keys = default;
        data.Schema["LabelAsKey"].Annotations.GetValue("KeyValues", ref keys);
        return keys.DenseValues().Select(k => k.ToString()).ToArray();
    }

    private void Evaluate(ITransformer model, IDataView testSet)
    {
        IDataView predictions = model.Transform(testSet);
        List<EvaluationRow> rows = mlContext.Data
            .CreateEnumerable<EvaluationRow>(predictions, reuseRowObject: false)
            .ToList();

        if (rows.Count == 0)
        {
            Console.WriteLine("Test kümesi boş, doğruluk hesaplanamadı.");
            return;
        }

        int correct = rows.Count(r => r.Label == r.PredictedLabel);
        Console.WriteLine();
        Console.WriteLine($"Test doğruluğu: %{100.0 * correct / rows.Count:0.0} ({correct}/{rows.Count})");

        foreach (var group in rows.GroupBy(r => r.Label).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            int ok = group.Count(r => r.PredictedLabel == r.Label);
            Console.WriteLine($"  {group.Key,-12} {ok}/{group.Count()}");
        }
    }
}