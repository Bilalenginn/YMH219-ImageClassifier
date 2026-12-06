using System.Text;

namespace ImageClassifier.App;

public partial class Form1 : Form
{
    private ImageClassifierService? _service;

    private readonly PictureBox _picture = new();
    private readonly Button _btnSelect = new();
    private readonly Button _btnFolder = new();
    private readonly Button _btnExport = new();
    private readonly Label _lblResult = new();
    private readonly ListView _lvScores = new();
    private readonly ListView _lvBatch = new();
    private readonly ProgressBar _progress = new();
    private readonly StatusStrip _status = new();
    private readonly ToolStripStatusLabel _statusLabel = new();

    private List<PredictionResult> _batchResults = new();

    public Form1()
    {
        InitializeComponent();
        BuildUi();
        Load += (_, _) => LoadModel();
        FormClosed += (_, _) => _service?.Dispose();
    }

    private void BuildUi()
    {
        Text = "YMH219 - Çiçek Sýnýflandýrýcý (ML.NET)";
        ClientSize = new Size(900, 600);
        MinimumSize = new Size(900, 600);
        StartPosition = FormStartPosition.CenterScreen;

        _btnSelect.Text = "Görüntü Seç...";
        _btnSelect.SetBounds(12, 12, 140, 34);
        _btnSelect.Click += (_, _) => SelectImage();

        _btnFolder.Text = "Klasör Tahmini...";
        _btnFolder.SetBounds(160, 12, 140, 34);
        _btnFolder.Click += async (_, _) => await PredictFolderAsync();

        _btnExport.Text = "Sonuçlarý CSV Kaydet";
        _btnExport.SetBounds(308, 12, 160, 34);
        _btnExport.Enabled = false;
        _btnExport.Click += (_, _) => ExportCsv();

        _picture.SetBounds(12, 56, 440, 330);
        _picture.BorderStyle = BorderStyle.FixedSingle;
        _picture.SizeMode = PictureBoxSizeMode.Zoom;
        _picture.BackColor = Color.WhiteSmoke;

        _lblResult.SetBounds(464, 56, 424, 60);
        _lblResult.Font = new Font("Segoe UI", 16, FontStyle.Bold);
        _lblResult.Text = "Bir görüntü seçin";

        _lvScores.SetBounds(464, 124, 424, 262);
        _lvScores.View = View.Details;
        _lvScores.FullRowSelect = true;
        _lvScores.GridLines = true;
        _lvScores.Columns.Add("Sýnýf", 220);
        _lvScores.Columns.Add("Olasýlýk", 180);

        _lvBatch.SetBounds(12, 396, 876, 150);
        _lvBatch.View = View.Details;
        _lvBatch.FullRowSelect = true;
        _lvBatch.GridLines = true;
        _lvBatch.Columns.Add("Dosya", 500);
        _lvBatch.Columns.Add("Tahmin", 200);
        _lvBatch.Columns.Add("Güven", 120);
        _lvBatch.SelectedIndexChanged += (_, _) => ShowSelectedBatchItem();

        _progress.SetBounds(12, 552, 876, 12);
        _progress.Visible = false;

        _status.Items.Add(_statusLabel);

        foreach (Control c in new Control[]
        { _btnSelect, _btnFolder, _btnExport, _picture, _lblResult, _lvScores, _lvBatch, _progress, _status })
            Controls.Add(c);

        // Pencere büyüyünce düzen bozulmasýn
        _picture.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom;
        _lblResult.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _lvScores.Anchor = AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom | AnchorStyles.Left;
        _lvBatch.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        _progress.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
    }

    private void LoadModel()
    {
        try
        {
            string dir = Path.Combine(AppContext.BaseDirectory, "Model");
            _service = new ImageClassifierService(
                Path.Combine(dir, "model.zip"),
                Path.Combine(dir, "labels.txt"));
            SetStatus($"Model yüklendi. Sýnýflar: {string.Join(", ", _service.Classes)}");
        }
        catch (Exception ex)
        {
            _btnSelect.Enabled = _btnFolder.Enabled = false;
            SetStatus("Model yüklenemedi.");
            MessageBox.Show(
                $"Model yüklenemedi:\n{ex.Message}\n\nÖnce ImageClassifier.Trainer projesini çalýþtýrýp model.zip üretin.",
                "Model Hatasý", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SelectImage()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Görüntü seç",
            Filter = "Görüntüler (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png"
        };
        if (dlg.ShowDialog(this) == DialogResult.OK)
            PredictSingle(dlg.FileName);
    }

    private void PredictSingle(string path)
    {
        if (_service is null) return;
        try
        {
            SetStatus("Tahmin yapýlýyor...");
            Cursor = Cursors.WaitCursor;
            var result = _service.Predict(path);

            // Dosyayý kilitlememek için kopyasýný göster
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read))
            using (var img = Image.FromStream(fs))
            {
                var old = _picture.Image;
                _picture.Image = new Bitmap(img);
                old?.Dispose();
            }
            ShowResult(result);
            SetStatus(result.Confidence < 0.80f
                ? "Düþük güven: görüntü bu 5 çiçek türünden biri olmayabilir."
                : $"Tamamlandý: {Path.GetFileName(path)}");
        }
        catch (Exception ex) when (ex is FileNotFoundException or NotSupportedException
                                       or InvalidDataException or IOException)
        {
            SetStatus("Hata: " + ex.Message);
            MessageBox.Show(ex.Message, "Görüntü Hatasý", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            SetStatus("Beklenmeyen hata.");
            MessageBox.Show($"Tahmin sýrasýnda hata oluþtu:\n{ex.Message}", "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void ShowResult(PredictionResult r)
    {
        const float Threshold = 0.80f;

        if (r.Confidence < Threshold)
        {
            _lblResult.Text = $"Emin deðilim: {r.Label} (%{r.Confidence * 100:F1})";
            _lblResult.ForeColor = Color.DarkOrange;
        }
        else
        {
            _lblResult.Text = $"{r.Label}  (%{r.Confidence * 100:F1})";
            _lblResult.ForeColor = Color.DarkGreen;
        }

        _lvScores.Items.Clear();
        foreach (var s in r.Scores)
            _lvScores.Items.Add(new ListViewItem(new[] { s.Label, $"%{s.Score * 100:F1}" }));
    }

    private async Task PredictFolderAsync()
    {
        if (_service is null) return;

        using var dlg = new FolderBrowserDialog { Description = "Görüntü klasörünü seçin" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        var files = Directory.EnumerateFiles(dlg.SelectedPath)
                             .Where(ImageClassifierService.IsSupported)
                             .ToList();
        if (files.Count == 0)
        {
            MessageBox.Show("Klasörde .jpg/.jpeg/.png dosyasý bulunamadý.", "Bilgi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _btnSelect.Enabled = _btnFolder.Enabled = _btnExport.Enabled = false;
        _lvBatch.Items.Clear();
        _batchResults = new List<PredictionResult>();
        _progress.Maximum = files.Count;
        _progress.Value = 0;
        _progress.Visible = true;

        int failed = 0;
        var service = _service;

        // Tahminler arka planda, sýrayla çalýþýr (PredictionEngine thread-safe deðil)
        await Task.Run(() =>
        {
            foreach (var file in files)
            {
                try
                {
                    var r = service.Predict(file);
                    _batchResults.Add(r);
                    BeginInvoke(() => _lvBatch.Items.Add(new ListViewItem(new[]
                        { Path.GetFileName(file), r.Label, $"%{r.Confidence * 100:F1}" })
                    { Tag = r }));
                }
                catch
                {
                    failed++;
                }
                BeginInvoke(() =>
                {
                    _progress.Value++;
                    SetStatus($"Ýþleniyor: {_progress.Value}/{files.Count}");
                });
            }
        });

        _progress.Visible = false;
        _btnSelect.Enabled = _btnFolder.Enabled = true;
        _btnExport.Enabled = _batchResults.Count > 0;
        SetStatus($"Klasör tamamlandý: {_batchResults.Count} baþarýlý, {failed} atlandý.");
    }

    private void ShowSelectedBatchItem()
    {
        if (_lvBatch.SelectedItems.Count == 0) return;
        if (_lvBatch.SelectedItems[0].Tag is PredictionResult r)
            PredictSingle(r.ImagePath);
    }

    private void ExportCsv()
    {
        using var dlg = new SaveFileDialog
        {
            Filter = "CSV (*.csv)|*.csv",
            FileName = "tahmin_sonuclari.csv"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            var sb = new StringBuilder("dosya;tahmin;guven\n");
            foreach (var r in _batchResults)
                sb.AppendLine($"{Path.GetFileName(r.ImagePath)};{r.Label};{r.Confidence:F4}");
            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
            SetStatus("Sonuçlar kaydedildi: " + dlg.FileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"Dosya kaydedilemedi:\n{ex.Message}", "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SetStatus(string text) => _statusLabel.Text = text;
}