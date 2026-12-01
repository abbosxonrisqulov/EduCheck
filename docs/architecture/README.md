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
