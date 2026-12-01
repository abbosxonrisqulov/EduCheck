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
| `appsettings.Production.json` | `ASPNETCORE_ENVIRONMENT=Production` | Kam log, avtomatik migratsiya o'chiq; ulanish satrlari muhit o'zgaruvchilaridan |
