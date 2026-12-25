# Makale Graf Analiz Uygulaması

Bu projede, JSON formatında verilen bilimsel makale verileri işlenerek makaleler arasındaki atıf ilişkileri **yönlü graf** olarak modellenmiş; bu graf üzerinde h-index analizi, betweenness centrality ve k-core decomposition hesaplamaları gerçekleştirilmiştir.

Her makale bir düğüm, her referans ilişkisi yönlü bir kenar olarak temsil edilmiş; kullanıcı etkileşimiyle h-core grafları kademeli olarak genişletilmiş ve nihai graf yönsüze çevrilerek merkezilik ve çekirdek analizleri yapılmıştır.

---

## Projenin Amacı
- JSON verilerini harici kütüphane kullanmadan okumak
- Makaleleri düğüm, referansları yönlü kenar olarak modellemek
- Graf istatistiklerini (atıf alan/veren, en çok atıf alan/veren) hesaplamak
- Bir makale için h-index / h-core / h-median değerlerini bulmak
- Düğüm etkileşimiyle h-core grafını kademeli olarak genişletmek
- Yönsüz graf üzerinde betweenness centrality hesaplamak
- k-core decomposition ile çekirdek alt grafı belirlemek
- Sonuçları etkileşimli olarak görselleştirmek

---

## Algoritma Akışı
1. JSON dosyasından `id`, `referenced_works`, başlık, yazar ve yıl alanları okunur.
2. Her makale için düğüm, her `referenced_works` girişi için yönlü kenar oluşturulur.
3. Atıf istatistikleri (toplam referans, verilen/alınan referans, en çok atıf alan/veren) hesaplanır.
4. Seçilen makaleye atıf yapanlar, kendi atıf sayılarına göre büyükten küçüğe sıralanır.
5. `atıf[i] >= i+1` koşulunu sağlayan en büyük değer h-index olarak belirlenir; ilk h makale h-core'u, ortancası h-median'ı verir.
6. Bir düğüme tıklanınca o makalenin h-core'u hesaplanıp mevcut grafa eklenir (kademeli genişleme).
7. Nihai graf yönsüze çevrilir ve Brandes algoritmasıyla tüm düğümlerin betweenness centrality değerleri hesaplanır.
8. Kullanıcının girdiği k değeri için derecesi k'dan küçük düğümler iteratif çıkarılarak k-core belirlenir.

---

## Grafiksel Çıktılar

### Örnek 1 – Tüm Graf ve İstatistikler
![Ornek1](images/ornek1.png)
JSON yüklendikten sonra tüm makaleler düğüm, referanslar yönlü kenar olarak çizilir.
Toplam makale sayısı, referans sayıları ve en çok atıf alan/veren makaleler panelde gösterilir.

---

### Örnek 2 – h-core Grafı ve Kademeli Genişleme
![Ornek2](images/ornek2.png)
Seçilen makalenin h-core'u çizilir; bir düğüme tıklanınca o makalenin h-core'u grafa eklenir.
Seçili düğüm, yeni eklenenler ve mevcut düğümler farklı renklerle gösterilir.

---

### Örnek 3 – Betweenness ve k-core Analizi
![Ornek3](images/ornek3.png)
Graf yönsüze çevrilerek tüm düğümler için betweenness centrality hesaplanır (en yüksek düğüm turuncu çerçeveli).
Girilen k değeri için k-core düğüm ve kenarları mor ve mavi renkle vurgulanır.

---

### Konsol / Panel Çıktısı
![Panel](images/panel.png)
Program, sol panel üzerinde:
- h-index ve h-median değerleri
- Betweenness centrality sıralaması
- Seçili makale bilgileri (id, yazarlar, başlık, yıl, atıf sayısı)
değerlerini sayısal olarak göstermektedir.

---

## Kullanılan Teknolojiler
- C# (.NET 8)
- WPF (Canvas tabanlı kendi çizim altyapısı)
- JSON veri formatı
- Sıfırdan yazılmış JSON ayrıştırıcı
- Graf modelleme ve graf algoritmaları
- h-index / Brandes betweenness / k-core decomposition
- Kuvvet-yönlü (force-directed) ve dairesel yerleşim
- Görselleştirme dışında harici kütüphane KULLANILMAMIŞTIR

---

## Derleme ve Çalıştırma

### Visual Studio 2022 ile
1. `MakaleGrafAnalizi.csproj` dosyasını açın.
2. F5 ile derleyip çalıştırın.

### Komut satırı ile (.NET 8 SDK kurulu, Windows gerekir)
```bash
dotnet run --project MakaleGrafAnalizi.csproj
```

Uygulama açıldıktan sonra **"JSON Dosyası Yükle"** ile veri kümesini (örnek: `ornek_makaleler.json`) seçin.
