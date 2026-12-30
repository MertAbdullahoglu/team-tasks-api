# Ekip Görev API'si

Küçük bir yazılım ekibinin görevlerini takip ettiği bir REST API. Görevler oluşturulur, bir kişiye atanır, alt görevlere bölünür ve To Do → In Progress → Done sırasıyla ilerler. Yönetici, ekibin iş yükünü bir raporda görebilir.

C#, .NET 10, EF Core ve SQLite ile yazıldı. .NET'i daha önce çok az kullanmıştım, büyük kısmını bu projede öğrendim. Bu nedenle geliştirme sürecinde kod, test ve belgeleri hazırlarken Claude Opus 5.6'dan yardım aldım.

Verdiğim kararlar ve nedenleri [KARARLAR.md](KARARLAR.md) dosyasında.

## Tasarım

[![Veri modeli](docs/diagrams/data-model.svg)](docs/README.md)

Kod yapısı, görev durumları ve yetkiler için diğer diyagramlar **[docs](docs/README.md)** sayfasında.

## Kurulum

Yalnızca [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) gerekiyor. Veritabanı sunucusu kurmaya gerek yok.

```
git clone https://github.com/MertAbdullahoglu/team-tasks-api.git
cd team-tasks-api
```

Aşağıdaki komutların hepsi bu klasörde çalıştırılır.

## Çalıştırma

```
dotnet run --project src/TeamTasks.Api
```

API `http://localhost:5164` adresinde açılır. İlk açılışta veritabanı ve dört kullanıcı kendiliğinden oluşur. Durdurmak için `Ctrl + C` kullanılır.

## Test

```
dotnet test
```

Testler geçici veritabanları kullanır, uygulamanın verisine dokunmaz. API açıksa önce durdurulmalıdır.

## Örnek veri

```
dotnet run --project src/TeamTasks.Api -- seed
```

Veritabanına 10.000 görev ekler ve kapanır. Her çalıştırmada 10.000 görev daha eklenir. Baştan başlamak için API kapalıyken `src/TeamTasks.Api/teamtasks.db` dosyası silinir.

## İstek gönderme

İsteği yapan kullanıcı `X-User-Id` header'ı ile belirtilir. Farklı bir kullanıcıyla istek atmak için bu sayı değiştirilir:

| Id | Kullanıcı | Rol |
|---|---|---|
| 1 | Ayşe | Yönetici |
| 2 | Mehmet | Üye |
| 3 | Zeynep | Üye |
| 4 | Can | Üye |

Örneğin Mehmet olarak görevleri listelemek için (Windows PowerShell'de `curl` yerine `curl.exe` yazılır):

```
curl -H "X-User-Id: 2" http://localhost:5164/api/tasks
```

Hazır istekler [TeamTasks.Api.http](src/TeamTasks.Api/TeamTasks.Api.http) dosyasındadır. VS Code'da REST Client eklentisiyle, Visual Studio'da doğrudan çalıştırılabilir. İstekler 1 numaralı görevi kullanır, bu yüzden boş bir veritabanında yukarıdan aşağıya sırayla gönderilmelidir.

## Adresler

| Adres | Ne yapar? |
|---|---|
| `GET /api/users` | Kullanıcıları listeler |
| `GET /api/tasks` | Görevleri listeler. `status`, `assigneeId`, `page` ve `pageSize` ile filtrelenir ve sayfalanır |
| `GET /api/tasks/{id}` | Görevi alt görevleriyle getirir |
| `POST /api/tasks` | Görev oluşturur |
| `PUT /api/tasks/{id}` | Görevi günceller |
| `DELETE /api/tasks/{id}` | Görevi siler |
| `POST /api/tasks/{id}/subtasks` | Alt görev ekler |
| `POST /api/tasks/{id}/subtasks/{subTaskId}/complete` | Alt görevi tamamlar |
| `POST /api/tasks/{id}/status-changes` | Görevin durumunu değiştirir |
| `GET /api/tasks/{id}/status-changes` | Durum geçmişini listeler |
| `GET /api/reports/workload` | İş yükü raporunu getirir |

Reddedilen istekler, nedenini anlatan ortak bir biçimde (ProblemDetails) döner:

| Kod | Anlamı |
|---|---|
| 400 | Gönderilen bilgi eksik veya hatalı |
| 401 | Kullanıcı belirtilmemiş veya bulunamadı |
| 403 | Kullanıcının bu işlem için yetkisi yok |
| 404 | Görev veya alt görev bulunamadı |
| 409 | İşlem bir iş kuralına uymuyor |

## Eksik kalan

Aynı anda gelen iki istek 3 aktif görev sınırını aşabilir. Nedenini ve nasıl önleyeceğimi KARARLAR.md dosyasındaki düşünme sorusunda anlattım.
