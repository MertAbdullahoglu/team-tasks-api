# Rapor ölçümü

İş yükü raporunun süresi, aynı 10.000 görevin iki kopyasında ölçülür. Aralarındaki tek fark indekslerdir:

- `new.db`: Projedeki indeksler
- `old.db`: EF Core'un kendiliğinden eklediği indeksler

Komutlar PowerShell'de, projenin ana klasöründe çalıştırılır. `.NET 10 SDK` dışında `sqlite3` komutu gerekir. Bu dosyalar uygulamanın kendi veritabanından (`teamtasks.db`) ayrıdır.

## 1. İki veritabanını hazırla

```powershell
$env:ConnectionStrings__Default = "Data Source=new.db"
dotnet run --project src/TeamTasks.Api -- seed
sqlite3 src/TeamTasks.Api/new.db ".backup src/TeamTasks.Api/old.db"
sqlite3 src/TeamTasks.Api/old.db ".read scripts/old-indexes.sql"
```

## 2. EF Core'un indeksleriyle ölç

API'yi `old.db` ile başlat:

```powershell
$env:ConnectionStrings__Default = "Data Source=old.db"
dotnet run --project src/TeamTasks.Api
```

İkinci bir terminalde indeksi göster ve ölç:

```powershell
sqlite3 src/TeamTasks.Api/old.db ".indexes Tasks"
./scripts/measure-report.ps1
```

Bitince ilk terminalde `Ctrl + C` ile API'yi durdur.

## 3. Projedeki indekslerle ölç

API'yi `new.db` ile başlat:

```powershell
$env:ConnectionStrings__Default = "Data Source=new.db"
dotnet run --project src/TeamTasks.Api
```

İkinci terminalde indeksi göster ve ölç:

```powershell
sqlite3 src/TeamTasks.Api/new.db ".indexes Tasks"
./scripts/measure-report.ps1
```

Bitince ilk terminalde `Ctrl + C` ile API'yi durdur.

## 4. Temizle

```powershell
Remove-Item Env:ConnectionStrings__Default
Remove-Item src/TeamTasks.Api/new.db, src/TeamTasks.Api/old.db
```
