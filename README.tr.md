# Makale Graf Analizi

[![Derleme](https://github.com/ceylintacr/article-graph-analysis/actions/workflows/build.yml/badge.svg)](https://github.com/ceylintacr/article-graph-analysis/actions/workflows/build.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-3E78B2)
![WPF](https://img.shields.io/badge/Aray%C3%BCz-WPF-B84A6B)

[English](README.md) · **Türkçe**

Bilimsel makalelerin birbirine yaptığı atıfları zaman çizgisi üzerinde çizer ve ağı bir arada tutan makaleleri bulur. Graf algoritmaları, harita yerleşimi ve JSON okuyucu C# ile sıfırdan yazıldı.

<p align="center"><img src="docs/demo.gif" alt="Bir makale seçiliyor, ondan adım adım keşfediliyor, sonra aradalık ve k-çekirdek gösteriliyor" width="860"></p>
<p align="center"><sub>Bir makale seçip haritayı ondan büyütmek, ardından en güçlü köprüler ve en sıkı bağlı grup.</sub></p>

## Neler yapıyor?

- Her makaleyi kendi yılına yerleştirir, böylece atıflar geçmişe doğru uzanır.
- Makaleleri başlık, yazar ya da ID ile bulur.
- **Keşif** tek bir makaleden başlar, tıkladığın her makalenin h-çekirdeğini haritaya ekler.
- **Aradalık**, ağın parçalarını birbirine bağlayan makaleleri gösterir.
- **k-çekirdek**, herkesin en az k kişiye bağlı olduğu grupları gösterir.
- Türkçe ve İngilizce çalışır.

Haritayı sürükleyerek taşıyabilir, fare tekerleğiyle yakınlaştırabilirsin.

## Çalıştırma

Windows ve .NET 10 SDK gerekir.

```bat
dotnet run --project src/ArticleGraph.App
```

Testler için:

```bat
dotnet run --project tests/ArticleGraph.Tests
```

## Ölçüler

| Ölçü | Buradaki anlamı |
|---|---|
| h-indeksi | Bu makaleye atıf yapanlardan h tanesinin kendisi de en az h atıf almışsa, bunu sağlayan en büyük h |
| h-çekirdeği | O h makale |
| h-medyanı | h-çekirdeğindeki atıf sayılarının ortancası |
| Aradalık | Diğer makaleler arasındaki en kısa yolların kaçının bu makaleden geçtiği (Brandes algoritması) |
| k-çekirdek | k'dan az bağlantısı olan makaleler tekrar tekrar çıkarılınca geriye kalanlar |

Aradalık ve k-çekirdek atıfların yönüne bakmaz, yalnızca haritadaki makaleleri hesaba katar.

## Veri

Uygulama, [OpenAlex](https://openalex.org)'ten alınmış 1.000 gerçek bilgisayarlı görü makalesiyle açılır. OpenAlex verisi serbestçe kullanılabilir (CC0). `data/small.json` ise deneme yapmak için uydurulmuş 12 makalelik bir liste.

Kendi dosyan böyle bir liste olmalı. Yalnızca `id` zorunlu.

```json
[
  {
    "id": "W2",
    "title": "Sonraki bir makale",
    "year": 2020,
    "authors": ["Ada Lovelace"],
    "venue": "Bir dergi",
    "referenced_works": ["W1"]
  }
]
```

## Klasörler

```
├── src/
│   ├── ArticleGraph.Core/   JSON okuyucu, graf, ölçüler, harita yerleşimi
│   └── ArticleGraph.App/    pencere
├── tests/
├── data/
└── ArticleGraph.slnx        hepsini Visual Studio'da açar
```

## Lisans

[MIT](LICENSE)
