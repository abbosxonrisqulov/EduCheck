# EduCheck

Informatika va dasturlash fanlaridan uy vazifalarini topshirish, kodni avtomatik tekshirish va baholash uchun veb-platforma.

## Texnologiyalar

| Qism | Texnologiya |
|---|---|
| Frontend | React + TypeScript + Vite |
| Backend | C# · ASP.NET Core Web API (.NET 10 LTS) · Clean Architecture |
| Ma'lumotlar bazasi | PostgreSQL 17 · EF Core + Npgsql |
| Kesh / navbat | Redis 7 |
| Loglash | Serilog |
| API hujjatlari | Swagger / OpenAPI |
| Testlar | xUnit |
| Lokal muhit | Docker Compose |

## Papkalar tuzilmasi

```
EduCheck/
├── frontend/            React + TS (Vite)
├── backend/
│   ├── EduCheck.sln
│   ├── EduCheck.API/            Controllers, Middleware, Extensions, Program.cs
│   ├── EduCheck.Application/    DTOs, Interfaces, Services, Validators
│   ├── EduCheck.Domain/         Entities, Enums, Common
│   ├── EduCheck.Infrastructure/ Persistence, Repositories, Identity, ExternalServices, BackgroundJobs
│   └── EduCheck.Tests/
├── infrastructure/      docker, judge0, nginx, monitoring
├── docs/                architecture, database, api, testing
├── docker-compose.yml
└── .env.example
```

## Talablar

- .NET SDK 10 (`dotnet --info` bilan tekshiring)
- Node.js LTS (20.19+ yoki 22+)
- Docker Desktop
- Git

## Lokal ishga tushirish

### 1. PostgreSQL va Redis

```bash
cp .env.example .env
docker compose up -d
docker compose ps        # ikkala servis "healthy" bo'lishi kerak
```

### 2. Backend

Birinchi marta (bir martalik sozlash): JWT kaliti va boshlang'ich administrator paroli `user-secrets` da saqlanadi,
repozitoriyga tushmaydi.

```powershell
cd backend\EduCheck.API
dotnet user-secrets set "Jwt:SigningKey" "$([guid]::NewGuid().ToString('N'))$([guid]::NewGuid().ToString('N'))"
dotnet user-secrets set "Seed:AdminPassword" "Admin12345"
cd ..
```

Ishga tushirish:

```bash
cd backend
dotnet restore
dotnet run --project EduCheck.API
```

Birinchi ishga tushishda jadvallar yaratiladi va `admin@educheck.local` administratori qo'shiladi
(parol yuqorida berilgan). Swagger'da sinash: [docs/api/auth.md](docs/api/auth.md).

**Demo ma'lumotlar (faqat Development).** 1 fan, 3 guruh (`DEMO-IT-101..103`), har birida 15 ta talaba va
guruhlarga e'lon qilingan "Ikki sonning yig'indisi" topshirig'i (2 ochiq, 3 yashirin test):

```powershell
cd backend
dotnet run --project EduCheck.API -- --Seed:Demo=true
# guruhlarni o'zingizning o'qituvchi akkauntingizga biriktirish uchun:
dotnet run --project EduCheck.API -- --Seed:Demo=true --Seed:DemoTeacherEmail=<email>
```

Talabalar: `talaba01@educheck.local` … `talaba45@educheck.local`, parol `Talaba12345`. `DemoTeacherEmail` berilmasa yoki
topilmasa `oqituvchi@educheck.local` / `Oqituvchi12345` yaratiladi. Qayta ishga tushirish takror yozuv yaratmaydi.

- Health: <http://localhost:5062/api/v1/health>
- PostgreSQL + Redis tekshiruvi (JSON, xato sababi bilan): <http://localhost:5062/api/v1/health/ready>
- Swagger UI: <http://localhost:5062/swagger>

Development muhitida API ishga tushganda EF Core migratsiyalari bazaga avtomatik qo'llanadi
(jadvallar yaratiladi). Qo'lda qo'llash va yangi migratsiya qo'shish: [docs/database](docs/database/README.md).

Kodni avtomatik tekshirish uchun Judge0 kerak: [docs/architecture/judge0.md](docs/architecture/judge0.md).
Judge0 ishlamaydigan Windows/Docker Desktop (cgroup v2) da development uchun Docker bajaruvchisi bor: `Execution:Provider=Docker` ([batafsil](docs/architecture/judge0.md#docker-bajaruvchisi-development-judge0siz)).
Usiz ham ilova ishlaydi, faqat urinishlar "Navbatda" holatida qoladi.

Testlar (Judge0 va Docker shart emas):

```bash
dotnet test
```

### 3. Frontend

```bash
cd frontend
npm install
npm run dev
```

<http://localhost:5173> ni oching va `admin@educheck.local` bilan kiring (`/api` so'rovlari Vite proxy orqali backendga boradi).

| Rol | Nima qila oladi |
|---|---|
| Administrator | Foydalanuvchilar (yaratish, rol, bloklash), barcha fanlar, guruhlar va topshiriqlar |
| O'qituvchi | O'z fanlari, guruhlari (kurator sifatida), topshiriqlar va test holatlari |
| Talaba | Guruhiga berilgan topshiriqlarni ko'radi, Monaco muharririda kod yozib yuboradi, urinishlar tarixini ko'radi |

## Muammolarni hal qilish

**`/api/v1/health/ready` → `Unhealthy`**

Development muhitida javobda har bir servis uchun `error` maydoni bor, u aniq sababni ko'rsatadi:

| `error` matni | Sababi va yechimi |
|---|---|
| `password authentication failed for user "educheck"` | Portda boshqa PostgreSQL (kompyuterga o'rnatilgani) ishlayapti yoki eski Docker volume boshqa parol bilan yaratilgan. `docker compose down -v` so'ng `docker compose up -d`. |
| `database "educheck" does not exist` | Volume oldin boshqa `POSTGRES_DB` bilan yaratilgan. `docker compose down -v` so'ng `docker compose up -d`. |
| `Failed to connect to 127.0.0.1:5433` | Konteyner ishlamayapti yoki `.env` dagi `POSTGRES_PORT` boshqa. `docker compose ps` bilan tekshiring. |

**API ishga tushmaydi: `Jwt:SigningKey sozlanmagan`**

`backend\EduCheck.API` papkasida `dotnet user-secrets list` bilan tekshiring va yuqoridagi bir martalik sozlash buyruqlarini bajaring.

**Login `admin@educheck.local` bilan ishlamaydi**

`Seed:AdminPassword` berilmagan bo'lsa admin yaratilmaydi (logda ogohlantirish chiqadi). Parolni o'rnatib, API'ni qayta ishga tushiring.
Admin allaqachon yaratilgan bo'lsa, parolni o'zgartirish uni yangilamaydi.

> `docker compose down -v` lokal bazadagi barcha ma'lumotlarni o'chiradi (hozircha unda hech narsa yo'q).

Docker'dagi PostgreSQL kompyuterdagi **5433** portda ochiladi: odatiy 5432 portni ko'pincha Windows'ga o'rnatilgan PostgreSQL egallab turadi.

## Xavfsizlik

- Parollar, kalitlar va ulanish satrlari repozitoriyga qo'shilmaydi. `.env` fayl `.gitignore` da.
- Development'dagi JWT kaliti va admin paroli `dotnet user-secrets` da (kompyuteringizdagi foydalanuvchi papkasida) saqlanadi.
- `appsettings.Development.json` dagi qiymatlar faqat lokal Docker konteynerlari uchun.
- Production sozlamalari muhit o'zgaruvchilari orqali beriladi (masalan, `ConnectionStrings__Postgres`).
  `appsettings.Production.json` da maxfiy qiymat yo'q, u faqat log darajasi va migratsiya rejimini belgilaydi.

## Serverga joylashtirish

Production stek (Caddy HTTPS, API, PostgreSQL, Redis, Judge0, kunlik zaxira, ixtiyoriy Uptime Kuma):

```bash
cp .env.production.example .env.production        # domen, parollar, JWT kaliti
cp infrastructure/judge0/judge0.conf.example infrastructure/judge0/judge0.conf
docker compose -f docker-compose.prod.yml --env-file .env.production up -d --build
```

Server talablari (cgroup v1), DNS, yangilash, zaxiradan tiklash, loglar va monitoring: [docs/deployment](docs/deployment/README.md).

## Hujjatlar

[Arxitektura](docs/architecture/README.md) · [API](docs/api/README.md) · [Baholash algoritmi](docs/architecture/grading.md) ·
[Ma'lumotlar bazasi](docs/database/README.md) · [Xavfsizlik](docs/security/README.md) · [Testlar](docs/testing/README.md) ·
[Foydalanuvchi qo'llanmasi](docs/user-guide/README.md) · [BMI](docs/bmi/README.md)

## Reja

| Hafta | Ish |
|---|---|
| 1 | Talablar, texnik muhit, Git va loyiha skeleti ✅ |
| 2 | Clean Architecture, ER-diagramma, PostgreSQL va EF Core migratsiyalari ✅ ([docs/database](docs/database/README.md)) |
| 3 | Autentifikatsiya, JWT va rollar ✅ ([docs/api/auth.md](docs/api/auth.md)) |
| 4 | Frontend asoslari (router, axios, login, layoutlar) va administrator/o'qituvchi interfeysi ✅ ([docs/architecture/frontend.md](docs/architecture/frontend.md)) |
| 5 | Fanlar, guruhlar, topshiriqlar va test holatlari ✅ ([docs/api/teaching.md](docs/api/teaching.md)) |
| 6 | Talaba kabineti, Monaco Editor va kod yuborish ✅ ([docs/api/submissions.md](docs/api/submissions.md)) |
| 7 | Judge0 integratsiyasi va avtomatik baholash ✅ ([docs/architecture/judge0.md](docs/architecture/judge0.md)) |
| 8 | AI yordamchi (OpenAI / Gemini / mahalliy model) va fon vazifalari ✅ ([docs/architecture/ai-assistant.md](docs/architecture/ai-assistant.md)) |
| 9 | Statistika, reyting, PDF/Excel eksport, bildirishnomalar, uz/ru/en tillari ✅ ([docs/api/statistics.md](docs/api/statistics.md)) |
| 10 | Xavfsizlik, audit jurnali, zaxira nusxalari va testlar (backend + Vitest) ✅ ([docs/security](docs/security/README.md), [docs/testing](docs/testing/README.md)) |
| 11 | Serverga joylashtirish (Docker, HTTPS, zaxira, monitoring), hujjatlar, foydalanuvchi qo'llanmasi va BMI materiallari ✅ ([docs/deployment](docs/deployment/README.md), [docs/user-guide](docs/user-guide/README.md), [docs/bmi](docs/bmi/README.md)) |
