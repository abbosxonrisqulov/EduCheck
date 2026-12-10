# Arxitektura

Backend Clean Architecture tamoyillari asosida 4 qatlamga bo'lingan:

```
EduCheck.API  ──►  EduCheck.Application  ──►  EduCheck.Domain
     │                    ▲
     └──►  EduCheck.Infrastructure ──┘
```

| Loyiha | Vazifasi | Bog'liqliklar |
|---|---|---|
| `EduCheck.Domain` | Entitylar, enumlar, umumiy domen tiplari | Hech narsaga bog'liq emas |
| `EduCheck.Application` | Use-case servislar, DTO, interfeyslar, validatorlar | Domain |
| `EduCheck.Infrastructure` | EF Core (PostgreSQL), Redis, tashqi servislar, fon vazifalari | Application, Domain |
| `EduCheck.API` | Controllerlar, middleware, DI, Swagger | Application, Infrastructure |
| `EduCheck.Tests` | xUnit unit va integration testlar | Barcha loyihalar |

`EduCheck.Tests/Architecture/LayerDependencyTests.cs` bu qoidalarni avtomatik tekshiradi.

## Ma'lumotlar qatlami

- Entitylar `EduCheck.Domain/Entities` da oddiy C# sinflari sifatida yoziladi (EF atributlarisiz).
- Jadval nomlari, indekslar, cheklovlar va bog'lanishlar `EduCheck.Infrastructure/Persistence/Configurations`
  dagi `IEntityTypeConfiguration<T>` sinflarida sozlanadi.
- ER-diagramma va migratsiya buyruqlari: [docs/database](../database/README.md).

## Konfiguratsiya

| Fayl | Qachon o'qiladi | Mazmuni |
|---|---|---|
| `appsettings.json` | Har doim | Umumiy sozlamalar, maxfiy qiymatlarsiz |
| `appsettings.Development.json` | `ASPNETCORE_ENVIRONMENT=Development` | Lokal Docker ulanishlari, batafsil log, migratsiyani avtomatik qo'llash |
| `appsettings.Production.json` | `ASPNETCORE_ENVIRONMENT=Production` | JSON loglar, reverse proxy rejimi; avtomatik migratsiya standart o'chiq (Docker Compose'da `Database__ApplyMigrationsOnStartup=true`), ulanish satrlari muhit o'zgaruvchilaridan |

## Komponentlar va ish oqimi

```
Brauzer (React 19 + Monaco) ──HTTPS──► Caddy ──/api──► EduCheck.API ──► PostgreSQL (asosiy ma'lumotlar, navbatlar)
                                                 │  │            └──► Redis (statistika keshi)
                                                 │  ├─ ExecutionWorker ──HTTP──► Judge0 (sandbox)
                                                 │  ├─ AiFeedbackWorker ──HTTPS──► AI provayder (ixtiyoriy)
                                                 │  └─ ReminderWorker (muddat eslatmalari)
```

Fon vazifalari API jarayoni ichidagi `BackgroundService` lar; navbat PostgreSQL jadvallarida (`FOR UPDATE SKIP LOCKED`),
shuning uchun alohida xabar brokeri kerak emas va API'ning bir nechta nusxasi xavfsiz ishlaydi.

## Batafsil hujjatlar

| Mavzu | Hujjat |
|---|---|
| Frontend | [frontend.md](frontend.md) |
| Kod bajarish (Judge0) | [judge0.md](judge0.md) |
| Baholash algoritmi, statistika, reyting | [grading.md](grading.md) |
| AI yordamchi | [ai-assistant.md](ai-assistant.md) |
| Ma'lumotlar bazasi (ER) | [../database](../database/README.md) |
| API | [../api](../api/README.md) |
| Xavfsizlik | [../security](../security/README.md) |
| Testlar va natijalar | [../testing](../testing/README.md) |
| Serverga joylashtirish | [../deployment](../deployment/README.md) |
| Foydalanuvchi qo'llanmasi | [../user-guide](../user-guide/README.md) |
| BMI materiallari | [../bmi](../bmi/README.md) |
