using ImageClassifier.Trainer;

// ...\ImageClassifier.Trainer\bin\Debug\net8.0\ konumundan 4 seviye yukarı = çözüm klasörü
string solutionDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
string datasetDir = Path.Combine(solutionDir, "data", "flowers");
string outputDir = Path.Combine(solutionDir, "ImageClassifier.App", "Model");
const int MaxImagesPerClass = 200;

try
{
    new ModelTrainer().Train(datasetDir, outputDir, MaxImagesPerClass);
}
catch (Exception ex) when (ex is DirectoryNotFoundException || ex is IOException || ex is InvalidOperationException)
{
    Console.WriteLine($"HATA: {ex.Message}");
}
catch (Exception ex)
{
    Console.WriteLine($"Beklenmeyen hata: {ex.GetType().Name} - {ex.Message}");

}

Console.WriteLine("\nBitti. Kapatmak için bir tuşa basın.");
Console.ReadKey();