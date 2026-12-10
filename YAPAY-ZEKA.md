# Yapay Zekâ Kullanım Günlüğü

Bu projede yapay zekâ araçlarını kullanmanız serbesttir. Bu dosya, onları
**nasıl** kullandığınızı gösterir: ne istediniz, ne aldınız, neyi kabul
ettiniz, neyi düzelttiniz ya da reddettiniz ve doğru olduğundan nasıl emin
oldunuz.

İyi bir kayıt kısa ve dürüsttür. "Hepsini yapay zekâ yazdı, çalıştı" bir
kayıt değildir; "testim kırıldı, nedeni şuydu, şöyle düzelttim" bir
kayıttır. **Reddettiğiniz ya da düzelttiğiniz öneriler, kabul ettiklerinizden
daha değerlidir.**

Her önemli adımda (yeni bir servis, bir hata, bir tasarım kararı) tabloya
bir satır ekleyin. Commit'lerinizle aynı gün yazın; sonradan hatırlamak zordur.

| Tarih | Araç | Ne istedim | Ne aldım | Ne yaptım: kabul / düzelttim / reddettim, neden | Nasıl doğruladım |
| ----- | ---- | ---------- | -------- | ----------------------------------------------- | ---------------- |
| 10.12 | Claude Code | Ara teslim için `Takim` kaydı, `TakimServisi` (ekleme kuralları), testler için `BellekDepo` ve 5 alan testi | `TakimServisi.EkleAsync` (boş ad / aynı ad / güç 1–100 dışı → `Hatali`, null → `ArgumentNullException`), `BellekDepo<T>`, `TakimServisiTestleri` | Kabul ettim | `dotnet build` uyarısız, `dotnet test` yeşil, GitHub Actions |

## Değişiklik isteği

Son teslimden sonra reponuza bir **issue** açılacak ve sizden bir değişiklik
istenecek. O değişikliği yaparken kullandığınız yapay zekâ adımlarını da bu
tabloya ekleyin ve pull request açıklamasında bu bölüme bağlantı verin.
