namespace ImageClassifier.Trainer;

public static class DatasetLoader
{
    private static readonly string[] Extensions = { ".jpg", ".jpeg", ".png" };

    // Her alt klasör bir sınıf (etiket) sayılır; sınıf başına en fazla maxPerClass görüntü alınır
    public static List<ImageData> Load(string folder, int maxPerClass)
    {
        if (!Directory.Exists(folder))
            throw new DirectoryNotFoundException(
                $"Veri seti klasörü bulunamadı: {folder}\nÖnce veri setini 'data\\flowers' altına indirin.");

        var result = new List<ImageData>();

        foreach (string classDir in Directory.GetDirectories(folder).OrderBy(d => d, StringComparer.Ordinal))
        {
            string label = Path.GetFileName(classDir);

            var files = Directory.GetFiles(classDir)
                .Where(f => Extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
                .OrderBy(f => f, StringComparer.Ordinal)
                .Take(maxPerClass);

            foreach (string file in files)
                result.Add(new ImageData { ImagePath = file, Label = label });
        }

        return result;
    }
}