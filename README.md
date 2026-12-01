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

```bash
cd backend
dotnet restore
dotnet run --project EduCheck.API
```

- Health: <http://localhost:5062/api/v1/health>
- PostgreSQL + Redis tekshiruvi: <http://localhost:5062/api/v1/health/ready>
- Swagger UI: <http://localhost:5062/swagger>

Testlar:

```bash
dotnet test
```

### 3. Frontend

```bash
cd frontend
npm install
npm run dev
```

<http://localhost:5173> sahifasi backend holatini ko'rsatadi (`/api` so'rovlari Vite proxy orqali backendga boradi).

## Xavfsizlik

- Parollar, kalitlar va ulanish satrlari repozitoriyga qo'shilmaydi. `.env` fayl `.gitignore` da.
- `appsettings.Development.json` dagi qiymatlar faqat lokal Docker konteynerlari uchun.
- Production sozlamalari muhit o'zgaruvchilari orqali beriladi (masalan, `ConnectionStrings__Postgres`).

## Reja

| Hafta | Ish |
|---|---|
| 1 | Talablar, texnik muhit, Git va loyiha skeleti ✅ |
| 2 | Clean Architecture, ER-diagramma, PostgreSQL va EF Core migratsiyalari |
| 3 | Autentifikatsiya, JWT va rollar |
| 4–11 | Loyiha rejasi hujjatiga qarang |
