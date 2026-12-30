# Kararlar

## 1. Kullanıcı `X-User-Id` header'ı ile belirtiliyor

**Karar:** Her isteğe kullanıcının id'si `X-User-Id` header'ı ile ekleniyor. Header yoksa veya kullanıcı bulunamazsa middleware isteği 401 ile reddediyor.

**Neden:** Vaka çalışmasında giriş ekranı ve JWT beklenmediği için basit bir yöntem seçtim. Header, `GET` ve `DELETE` dahil bütün isteklerde aynı şekilde çalışıyor.

**Alternatif:** Kullanıcıyı adreste (`?userId=2`) gönderebilir veya JWT ile giriş yapabilirdim.

**Bedeli:** Güvenli değil. Mehmet kendi id'si yerine yöneticinin id'sini yazarsa başkalarının görevlerinin durumunu değiştirebilir ve geçmişe Ayşe'nin adı yazılır. Gerçek bir üründe kimlik doğrulama gerekir.

## 2. İş kuralları tek serviste

**Karar:** Beş iş kuralının hepsi `TaskService` içinde. Controller yalnızca isteği alıp servise iletiyor, model sınıfları da yalnızca veri taşıyor.

**Neden:** 3 aktif görev sınırı iki yerde gerekiyor: görev başlatılırken ve başka birine atanırken. İkisi de servisteki aynı metodu çağırıyor, bu yüzden sınır değişirse tek bir yeri düzeltmek yetiyor. Bütün kuralları tek dosyada okumak da kolay.

**Alternatif:** Kuralları `TaskItem` sınıfının içine yazabilirdim. Ama bir görev yalnızca kendini biliyor, 3 görev sınırı için kişinin diğer görevlerini veritabanından saymak gerekiyor. Kurallar iki yere bölünürdü.

**Bedeli:** `Status` alanı dışarıdan değiştirilebiliyor. İleride biri servisi kullanmadan `task.Status = Done` yazarsa kurallar atlanır ve bunu derleyici engellemez.

## 3. Veritabanı SQLite, erişim EF Core

**Karar:** Veritabanı olarak SQLite, erişim için EF Core kullandım. Tablolar ve dört kullanıcı ilk açılışta kendiliğinden oluşuyor.

**Neden:** Projeyi indirip denemek isteyen kişi veritabanı sunucusu kurmak ve ortam hazırlamakla uğraşmıyor. Dört kişilik bir ekip için SQLite yeterli. EF Core da tabloları model sınıflarından oluşturuyor, basit kayıt işlemlerinde SQL yazmam gerekmiyor.

**Alternatif:** SQL Server veya MySQL kullanabilirdim. EF Core yerine bütün SQL'i elle de yazabilirdim.

**Bedeli:** SQLite aynı anda tek bir yazma işlemine izin veriyor. Şifresi de yok, dosyaya erişen biri veriyi değiştirebilir. Rapordaki `julianday` SQLite'a özel olduğu için veritabanı değişirse sorgu da değişmeli.

## 4. İş yükü raporu SQL ile yazıldı

**Karar:** İş yükü raporunu tek bir SQL sorgusuyla hazırladım. Projenin geri kalanı EF Core kullanıyor.

**Neden:** Hesabı veritabanı yapıyor ve yalnızca sonucu gönderiyor. Görevlerin başlangıç ve bitişi arasındaki sürenin ortalamasını EF Core ile yazdığımda SQL'e çevrilmedi, bu yüzden sorguyu kendim yazdım.

**Alternatif:** Bütün görevleri belleğe alıp ortalamayı C#'ta hesaplayabilirdim. Dört satırlık sonuç için 10.000 görev taşınırdı.

**Bedeli:** SQL kodun içinde metin olarak duruyor. Bir sütun adı yanlışsa derleyici fark etmez, hata sorgu çalışınca çıkar. Rapor testleri bunu yakalıyor.

## 5. Testler API'ye istek gönderiyor

**Karar:** Testler API'yi geçici bir SQLite dosyasıyla açıyor ve HTTP isteği gönderiyor. Her test boş bir veritabanıyla başlıyor.

**Neden:** 3 aktif görev sınırı gibi kurallar veritabanındaki görevlere bakıyor. İstek göndererek kuralla birlikte `X-User-Id` kontrolünü ve dönen 403, 409 kodlarını da denemiş oluyorum.

**Alternatif:** `TaskService` metotlarını doğrudan çağıran unit testler yazabilirdim. Bunlar daha hızlı çalışırdı ama hata kodlarını denemezdi.

**Bedeli:** Testler daha yavaş, 15 test yaklaşık 4 saniye sürüyor. Bir test kaldığında sorunun hangi parçada olduğunu ayrıca aramak gerekiyor.

## İş yükü raporu

**Sorgu:** Kullanıcılardan başlıyor, `LEFT JOIN` ile görevlerine ve her görevin başlama ve bitiş kaydına bağlanıyor. Sonra kullanıcıya göre gruplayıp üç değeri hesaplıyor. `LEFT JOIN` sayesinde hiç görevi olmayan kullanıcılar da raporda kalıyor.

**İndeksler:**

- `Tasks (AssigneeId, Status, DueDate)`
- `StatusChanges (TaskItemId, ToStatus, ChangedAt)`

Raporun bu iki tablodan okuduğu bütün sütunlar indekslerde olduğu için SQLite tabloların kendisini okumuyor.

**Ölçüm:** Aynı 10.000 görevin iki kopyasını hazırladım, tek farkları indeksler. Kendi bilgisayarımda çalışan API'den raporu art arda 200 kez istedim ve sürelerin ortancasını aldım. Bunu her kopya için 9 kez tekrarladım. Komutlar [rapor ölçümü](docs/report-measurement.md) sayfasında.

| İndeksler | Süre |
|---|---|
| EF Core'un kendiliğinden eklediği (`AssigneeId` ve `TaskItemId`) | 10,6 – 12,2 ms |
| Rapor için genişlettiklerim (yukarıdaki iki indeks) | 9,1 – 10,7 ms |

EF Core'un indeksleriyle:

![EF Core'un indeksleriyle ölçümün konsol çıktısı](docs/images/report-ef-indexes.png)

Genişletilmiş indekslerle:

![Genişletilmiş indekslerle ölçümün konsol çıktısı](docs/images/report-our-indexes.png)

Kazanç yaklaşık %15, yani rapor bu veri miktarında zaten hızlıydı. Uygulama açıldıktan sonraki ilk rapor isteği yaklaşık 330 ms sürüyor.

## Düşünme sorusu

**1. Benim kodumda ne olur?**

İki istek de başarılı olabilir ve Mehmet'in 4 aktif görevi olur. Çünkü önce görevleri sayıyorum, sonra kaydediyorum. İkinci istek, birincisi kaydedilmeden sayarsa o da 2 görev görür.

**2. Sınırın aşılmasını nasıl önlerim?**

İstekleri sıraya alırdım. Bir istek görevleri sayıp kaydedene kadar diğeri beklerdi. Sırası gelince artık 3 görev sayar ve şu anki kural onu 409 ile reddederdi.

## Belgede yazmayan durumlar

- **Biten göreve alt görev eklenemiyor.** Eklenebilseydi tamamlanmamış alt görevi olan bitmiş bir görev oluşurdu.
- **Bir üye, görevi önce kendine atayıp sonra durumunu değiştirebilir.** Belgede bütün kullanıcıların görevleri güncelleyebildiği yazdığı için atamayı kısıtlamadım.
- **Son 30 günde görev bitirmeyen kullanıcının ortalaması `null` dönüyor.** 0 dönseydi görevlerini hemen bitirmiş gibi görünürdü.
- **Saatler UTC olarak tutuluyor.** Türkiye'de 00.00 – 03.00 arasında rapor hâlâ önceki günü bugün sayıyor.
- **Görev silinince geçmişi de siliniyor.**
