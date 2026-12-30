# Tasarım

## Veri modeli

![Veri modeli](diagrams/data-model.svg)

## Kod yapısı

Bir görev isteği yukarıdan aşağıya ilerler. Reddedilirse sağdaki yoldan hata cevabına dönüşür.

![Kod yapısı](diagrams/code-structure.svg)

`UsersController` yalnızca kullanıcıları listelediği için servis kullanmadan doğrudan `AppDbContext`'e gider.

İş yükü raporu da aynı yolu `ReportsController` ve `ReportService` ile izler.

## Görev durumları

Okların üstünde yapılan işlem, köşeli parantez içinde ise şartı yazar. Görevler geri taşınamaz.

![Görev durumları](diagrams/task-status.svg)

## Kim ne yapabilir?

| İşlem | Atanan kişi | Yönetici | Diğer üyeler |
|---|:---:|:---:|:---:|
| Görev oluşturma, görüntüleme, güncelleme ve silme | ✓ | ✓ | ✓ |
| Alt görev ekleme ve tamamlama | ✓ | ✓ | ✓ |
| Görevin durumunu değiştirme | ✓ | ✓ | ✗ |

Durum değiştirme isteği şu sırayla kontrol edilir:

![Durum değiştirme isteğinin kontrol sırası](diagrams/status-change-flow.svg)

Diyagramların PlantUML kaynakları [diagrams](diagrams) klasöründedir.
