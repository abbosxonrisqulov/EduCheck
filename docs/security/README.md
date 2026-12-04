# Xavfsizlik (10-hafta)

## Tahdidlar va himoya choralari

| Tahdid | Himoya | Qayerda |
|---|---|---|
| Talaba kodi serverda zararli amal bajaradi | Kod API jarayonida **hech qachon bajarilmaydi**. Faqat Judge0 sandbox'ida (isolate, cgroups), tarmoqsiz (`enable_network=false`), vaqt/xotira/jarayon limitlari bilan | `Judge0CodeExecutor`, [judge0.md](../architecture/judge0.md) |
| Yashirin testlarni bilib olish | Yashirin testlarning kirish/chiqishi talabaga, frontendga va AI'ga **berilmaydi**; "Sinab ko'rish" faqat ochiq testlarda ishlaydi; stderr/stdout orqali sizish ham AI promptidan olib tashlangan | `SubmissionService.GetAsync`, `AiPromptBuilder` (testlar bilan tekshiriladi) |
| Parol tanlash (brute force) | IP bo'yicha login limiti (daqiqasiga 10), 5 ta xato urinishdan keyin hisob 15 daqiqa bloklanadi, parollar PBKDF2 xeshda | `AuthExtensions`, `User.RegisterFailedLogin` |
| Token o'g'irlanishi | Qisqa access token (15 daq), refresh token rotatsiyasi, qayta ishlatilsa barcha sessiyalar bekor qilinadi; refresh token bazada faqat xesh ko'rinishida | `AuthService` |
| Bloklangan foydalanuvchi | Access token muddati tugashini kutmasdan rad etiladi (holat 30 soniya keshlanadi, bloklashda kesh darhol tozalanadi) | `ActiveUserValidator` |
| Ruxsatsiz kirish (IDOR) | Har bir endpoint `[Authorize]` yoki aniq `[AllowAnonymous]` (reflection testi tekshiradi). Rol siyosatlari + servis darajasida egalik tekshiruvi: talaba faqat o'z urinishini, o'qituvchi faqat o'z fanini ko'radi | `Policies`, servislar, `SecurityTests` |
| Resurslarni tugatish (DoS) | Umumiy limit (foydalanuvchi/IP bo'yicha daqiqasiga 300), "Sinab ko'rish" va AI uchun alohida limit, yuborishlar orasida 10 soniya, kod 64 KB, so'rov tanasi 1 MB, AI uchun kunlik limit | `AuthExtensions`, `RequestBodyLimitMiddleware`, `SubmissionRules`, `AiFeedbackOptions` |
| SQL injection | Faqat EF Core LINQ va parametrlangan `FormattableString` so'rovlar | Repozitoriylar |
| XSS | React barcha matnni ekranlaydi; `dangerouslySetInnerHTML` ishlatilmaydi; AI javobi oddiy matn sifatida ko'rsatiladi (frontend testi bor). API javoblarida qattiq CSP | `SecurityHeadersMiddleware`, `AiFeedbackPanel.test.tsx` |
| Excel formula injection | Foydalanuvchi matni katakka **matn** sifatida yoziladi, formula sifatida emas (test bor) | `ReportExporter`, `ExcelExport_DoesNotEvaluateFormulasFromUserData` |
| Clickjacking, MIME sniffing | `X-Frame-Options: DENY`, `frame-ancestors 'none'`, `X-Content-Type-Options: nosniff` | `SecurityHeadersMiddleware` |
| Shaxsiy ma'lumotlar keshda qolishi | API javoblarida `Cache-Control: no-store` | `SecurityHeadersMiddleware` |
| CORS orqali boshqa saytdan so'rov | Faqat sozlangan originlar, aniq metodlar va sarlavhalar | `ServiceCollectionExtensions` |
| Shifrlanmagan ulanish | Production'da HSTS va HTTPS'ga yo'naltirish; nginx TLS'ni tugatadi (11-hafta) | `Program.cs` |
| Maxfiy kalitlar oshkor bo'lishi | Kalitlar repozitoriyda yo'q: Development'da `dotnet user-secrets`, Production'da muhit o'zgaruvchilari / Docker secrets. JWT kaliti kamida 32 belgi bo'lmasa API ishga tushmaydi. `Server` sarlavhasi o'chirilgan, Production'da xato tafsilotlari yashiriladi | `JwtOptionsValidator`, `GlobalExceptionMiddleware` |
| Kim nima qilgani noma'lum | Audit jurnali: kirish/chiqish, xato urinishlar, token qayta ishlatilishi, foydalanuvchi/rol/holat o'zgarishi, topshiriq va testlar, baho o'zgartirish, AI so'rovlari. Faqat administrator ko'radi, o'zgartirib bo'lmaydi | `ActivityLog`, `GET /api/v1/audit-logs`, `/admin/audit` |
| Ma'lumot yo'qolishi | Kunlik `pg_dump` zaxirasi, tekshiruv (`pg_restore --list`) va 14 kunlik saqlash; tiklash skripti | [infrastructure/backup](../../infrastructure/backup) |

## Maxfiy sozlamalar

| Kalit | Development | Production |
|---|---|---|
| `Jwt:SigningKey` | `dotnet user-secrets set "Jwt:SigningKey" "<64 belgi>"` | `Jwt__SigningKey` |
| `ConnectionStrings:Postgres` | user-secrets | `ConnectionStrings__Postgres` |
| `Seed:AdminPassword` | user-secrets | `Seed__AdminPassword` (birinchi ishga tushishdan keyin olib tashlang) |
| `Ai:ApiKey` | user-secrets | `Ai__ApiKey` |
| `Judge0:AuthToken` | user-secrets | `Judge0__AuthToken` |

Tasodifiy kalit yaratish: `openssl rand -base64 48`.

## Xavfsizlik sozlamalari

| Sozlama | Standart | Izoh |
|---|---|---|
| `Security:MaxRequestBodyKb` | 1024 | so'rov tanasi limiti |
| `Security:BehindReverseProxy` | false | nginx ortida `true`: haqiqiy IP `X-Forwarded-For` dan olinadi. API'ni tashqariga to'g'ridan-to'g'ri ochmang |
| `Security:HttpsRedirection` | true | Production'da HTTP → HTTPS (TLS nginx'da bo'lsa ham zarar qilmaydi) |
| `RateLimiting:GlobalPermitPerMinute` | 300 | |
| `RateLimiting:AuthPermitPerMinute` | 10 | login/register/refresh, IP bo'yicha |
| `RateLimiting:RunPermitPerMinute` | 10 | "Sinab ko'rish" va AI so'rovi, foydalanuvchi bo'yicha |
