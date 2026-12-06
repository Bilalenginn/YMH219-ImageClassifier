# YMH219 - ML.NET Görüntü Sınıflandırıcı

Eğitilmiş bir ML.NET modeliyle çiçek fotoğraflarını sınıflandıran Windows Forms uygulaması. Kullanıcı bir görüntü seçer, uygulama görüntüyü gösterir ve tahmin edilen sınıfı güven skoruyla birlikte listeler.

**Öğrenci:** Bilal Engin



## Ekran Görüntüleri

| Tek görüntü tahmini | Sonuçlar |
|---|---|
|<img width="445" height="317" alt="image1" src="https://github.com/user-attachments/assets/07a719b1-36cc-4c57-a2d7-c0f0aabb9093" />|<img width="229" height="257" alt="image2" src="https://github.com/user-attachments/assets/faa87102-ec6d-4956-8d9a-3b647284d273" />|

## Proje Amacı

Transfer öğrenme ile bir görüntü sınıflandırma modeli eğitmek (kod ile), bu modeli bir masaüstü uygulamasında kullanmak ve hata durumlarını kullanıcıya anlaşılır biçimde bildirmek.

## Özellikler

- Görüntü seçme (.jpg, .jpeg, .png) ve PictureBox'ta gösterme
- Tahmin edilen sınıf ve güven skoru (yüzde)
- Tüm sınıfların olasılıklarını büyükten küçüğe listeleme
- Klasördeki tüm görüntüler için toplu tahmin (arka planda, ilerleme çubuğuyla)
- Toplu sonuçları CSV dosyasına kaydetme
- Hata yönetimi: model veya etiket dosyası eksik, dosya bulunamadı, desteklenmeyen uzantı, bozuk görüntü

## Kullanılan Teknolojiler

- C# / .NET 8, Windows Forms
- ML.NET (transfer öğrenme, MobileNetV2)

| NuGet paketi | Sürüm | Proje |
|---|---|---|
| Microsoft.ML | 6.0.0 | Trainer, App |
| Microsoft.ML.ImageAnalytics | 6.0.0 | Trainer, App |
| Microsoft.ML.Vision | 6.0.0 | Trainer, App |
| SciSharp.TensorFlow.Redist | 2.10.0 | Trainer, App |

> Not: Microsoft.ML.Vision ile TensorFlow yerel kütüphanesinin sürümleri uyumlu olmalıdır. Eski Redist sürümlerinde `TF_StringInit` hatası alınır.

## Veri Seti ve Eğitim Ortamı

- **Veri seti:** TensorFlow `flower_photos` (CC-BY lisanslı)
- **Kategori sayısı:** 5 (daisy, dandelion, roses, sunflowers, tulips)
- **Kullanılan görüntü:** Her sınıftan en fazla 200, toplam 1000
- **Bölme:** %70 eğitim, %15 doğrulama, %15 test
- **Model:** MobileNetV2 tabanlı transfer öğrenme (`ImageClassificationTrainer`)
- **Eğitim ortamı:** CPU (GPU kullanılmadı), Windows
- **Test doğruluğu:** %89,2 (132/148)

| Sınıf | Doğru / Toplam |
|---|---|
| daisy | 31 / 34 |
| dandelion | 27 / 30 |
| roses | 28 / 32 |
| sunflowers | 28 / 31 |
| tulips | 18 / 21 |

Veri seti repoya eklenmemiştir (`data/` klasörü `.gitignore`'dadır). Eğitilmiş model (`model.zip`, yaklaşık 21,8 MB) ve `labels.txt` repoda `ImageClassifier.App/Model` altındadır.

## Proje Yapısı

```
YMH219-ImageClassifier/
├── ImageClassifier.Trainer/   Model eğitim konsol uygulaması
│   ├── ImageData.cs
│   ├── DatasetLoader.cs
│   ├── ModelTrainer.cs
│   └── Program.cs
└── ImageClassifier.App/       Windows Forms uygulaması
    ├── Models.cs                  ModelInput, ModelOutput, PredictionResult
    ├── ImageClassifierService.cs  Model yükleme ve tahmin
    ├── Form1.cs                   Arayüz
    └── Model/                     model.zip, labels.txt
```

Arayüz ile tahmin mantığı ayrıdır: `ImageClassifierService` form bilmeden çalışır, hatalar istisna olarak fırlatılır ve `Form1` kullanıcıya gösterir.

## Çalıştırma

1. Repoyu klonlayın ve `YMH219-ImageClassifier.sln` dosyasını Visual Studio 2022'de açın (.NET 8 SDK gerekir).
2. NuGet paketlerinin geri yüklenmesini bekleyin.
3. Başlangıç projesini `ImageClassifier.App` yapıp **Ctrl+F5** ile çalıştırın. Hazır model repoda olduğu için yeniden eğitim gerekmez.

### Modeli yeniden eğitmek (isteğe bağlı)

1. `flower_photos` veri setini indirip `data/flowers/` altına, her sınıf ayrı klasör olacak şekilde açın.
2. Başlangıç projesini `ImageClassifier.Trainer` yapıp çalıştırın. CPU'da birkaç dakika sürer.
3. Eğitim bitince `model.zip` ve `labels.txt` `ImageClassifier.App/Model` klasörüne yazılır.

## Sınırlılıklar

- Model yalnızca 5 çiçek türünü tanır. Başka bir nesne de bu 5 sınıftan birine atanır. Güven skorunun düşük olması bu durumda tek ipucudur.
- Doğruluk %89,2'dir. En çok hata tulips ve roses sınıflarında görülür.
- Eğitimde sınıf başına 200 görüntü kullanıldığı için küçük bir veri seti söz konusudur. Tüm veri setiyle daha yüksek doğruluk beklenir.
- Yalnızca Windows'ta çalışır (Windows Forms).
- Toplu tahmin görüntüleri sırayla işler, çok büyük klasörlerde yavaş olabilir.

## Lisans ve Kaynaklar

- Veri seti: TensorFlow `flower_photos`, CC-BY lisansı
- ML.NET görüntü sınıflandırma öğreticisi (Microsoft Learn)
