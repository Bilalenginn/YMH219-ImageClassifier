using Microsoft.ML.Data;

namespace ImageClassifier.App;

/// <summary>Modelin girdi şeması (eğitimdeki şemayla uyumlu).</summary>
public class ModelInput
{
    public byte[] Image { get; set; } = Array.Empty<byte>();
    public uint LabelAsKey { get; set; }
    public string ImagePath { get; set; } = "";
    public string Label { get; set; } = "";
}

/// <summary>Modelin çıktı şeması.</summary>
public class ModelOutput
{
    public string PredictedLabel { get; set; } = "";
    public float[] Score { get; set; } = Array.Empty<float>();
}

public record ClassScore(string Label, float Score);

public record PredictionResult(
    string ImagePath,
    string Label,
    float Confidence,
    IReadOnlyList<ClassScore> Scores);