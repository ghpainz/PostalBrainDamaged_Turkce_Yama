# POSTAL: Brain Damaged - Türkçe Yama

Steam sürümü için Türkçe yama. Menüler, altyazılar, bölüm hikayeleri, ansiklopedi, öğreticiler, bildirimler ve DLC metinleri Türkçeye çevrildi (1176 metin). Oyunun yazı tiplerine Türkçe harfler eklendi.

**[Yamayı indir](../../releases/latest)**

![Ana menü](ekran-goruntuleri/ana-menu.jpg)

| | |
|---|---|
| ![Giriş sahnesi](ekran-goruntuleri/giris-sahnesi.jpg) | ![Bölüm ekranı](ekran-goruntuleri/bolum-ekrani.jpg) |
| ![Ansiklopedi](ekran-goruntuleri/ansiklopedi.jpg) | ![Oyun içi](ekran-goruntuleri/oyun-ici.jpg) |

## Kurulum

1. [Son sürümdeki](../../releases/latest) zip dosyasını indirip bir klasöre çıkar.
2. Oyun kapalıyken `KUR.bat` dosyasına çift tıkla. Oyun klasörü otomatik bulunur, bulunamazsa sorulur.
3. Oyunu aç. Türkçe, İngilizcenin yerine geçtiği için ayrıca dil seçmen gerekmez. Oyunda daha önce başka bir dil seçtiysen dil ayarından **Türkçe** yap.

Yaklaşık 2 GB boş alan gerekir, çünkü orijinal dosyaların yedeği saklanır. Windows "bilgisayarınızı korudu" uyarısı gösterirse *Ek bilgi > Yine de çalıştır* de.

## Kaldırma

Oyun kapalıyken `KALDIR.bat` dosyasına çift tıkla. Orijinal dosyalar geri yüklenir, İngilizce geri gelir.

## Bilmen gerekenler

- Yama, **21193832** numaralı Steam sürümü içindir. Farklı bir sürümde kurulum durur ve hiçbir dosyayı değiştirmez.
- Steam'de "Oyun dosyalarının bütünlüğünü doğrula" yapılırsa yama silinir. `KUR.bat` dosyasını yeniden çalıştırman yeterli.
- Kayıt dosyalarına dokunulmaz.
- Seslendirme ve tabela gibi resim halindeki yazılar İngilizcedir.

## Nasıl çalışır?

`dosyalar/turkce.yama` oyunun tam dosyalarını içermez, yalnızca değişen kısımları tutar. Kurulum aracı oyun dosyalarının sürümünü doğrular, yeni dosyaları hazırlayıp yerine koyar ve bir hata olursa değişiklikleri geri alır. Aracın kaynak kodu açıktır: `dosyalar/yama.ps1` ve `dosyalar/Yama.cs`.

## Hak sahipleri

Bu, resmi olmayan ve ücretsiz bir hayran çevirisidir. Kullanmak için oyunun kendisine sahip olman gerekir. POSTAL: Brain Damaged ve içerikleri Running With Scissors, Hyperstrange ve CreativeForge Games'e aittir.
