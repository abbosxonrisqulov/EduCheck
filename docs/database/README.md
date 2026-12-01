# EduCheck ma'lumotlar bazasi

PostgreSQL 17, Entity Framework Core 10 (Npgsql). Jadval va ustun nomlari `snake_case`
(`EFCore.NamingConventions`). Barcha birlamchi kalitlar `uuid` (UUID v7), faqat `roles.id` butun son
(`UserRole` enum: 1 = Admin, 2 = Teacher, 3 = Student). Vaqtlar `timestamp with time zone`, UTC'da.

Kod joylashuvi:

| Nima | Qayerda |
|---|---|
| Entity sinflari (EF'ga bog'liq emas) | `backend/EduCheck.Domain/Entities` |
| Jadval sozlamalari (`IEntityTypeConfiguration`) | `backend/EduCheck.Infrastructure/Persistence/Configurations` |
| `ApplicationDbContext` | `backend/EduCheck.Infrastructure/Persistence/ApplicationDbContext.cs` |
| Migratsiyalar | `backend/EduCheck.Infrastructure/Persistence/Migrations` |

## ER-diagramma

```mermaid
erDiagram
    roles ||--o{ users : "role_id"
    users ||--o{ group_members : "user_id"
    groups ||--o{ group_members : "group_id"
    users |o--o{ groups : "curator_id"
    users ||--o{ subjects : "teacher_id"
    subjects ||--o{ enrollments : "subject_id"
    users ||--o{ enrollments : "student_id"
    subjects ||--o{ assignments : "subject_id"
    users ||--o{ assignments : "created_by_id"
    assignments ||--o{ assignment_groups : "assignment_id"
    groups ||--o{ assignment_groups : "group_id"
    assignments ||--o{ test_cases : "assignment_id"
    assignments ||--o{ submissions : "assignment_id"
    users ||--o{ submissions : "student_id"
    submissions ||--o{ execution_jobs : "submission_id"
    execution_jobs ||--o{ execution_results : "execution_job_id"
    test_cases ||--o{ execution_results : "test_case_id"
    submissions ||--o| grades : "submission_id"
    users |o--o{ grades : "graded_by_id"
    submissions ||--o{ ai_feedback : "submission_id"
    users ||--o{ notifications : "user_id"
    users ||--o{ refresh_tokens : "user_id"
    users |o--o{ activity_logs : "user_id"

    roles {
        int id PK
        varchar name UK
        varchar description
    }
    users {
        uuid id PK
        varchar email
        varchar normalized_email UK
        varchar password_hash
        varchar first_name
        varchar last_name
        int role_id FK
        bool is_active
        timestamptz last_login_at_utc
        int failed_login_count
        timestamptz lockout_end_utc
    }
    groups {
        uuid id PK
        varchar name UK
        varchar description
        smallint academic_year
        uuid curator_id FK
    }
    group_members {
        uuid id PK
        uuid group_id FK
        uuid user_id FK
        timestamptz joined_at_utc
    }
    subjects {
        uuid id PK
        varchar name
        varchar code UK
        varchar description
        uuid teacher_id FK
    }
    enrollments {
        uuid id PK
        uuid subject_id FK
        uuid student_id FK
        timestamptz enrolled_at_utc
        bool is_active
    }
    assignments {
        uuid id PK
        uuid subject_id FK
        uuid created_by_id FK
        varchar title
        text description
        varchar language
        varchar status
        timestamptz published_at_utc
        timestamptz due_at_utc
        numeric max_score
        int max_attempts
        int time_limit_ms
        int memory_limit_kb
    }
    assignment_groups {
        uuid id PK
        uuid assignment_id FK
        uuid group_id FK
        timestamptz due_at_utc_override
    }
    test_cases {
        uuid id PK
        uuid assignment_id FK
        text input
        text expected_output
        bool is_hidden
        numeric weight
        int order_index
    }
    submissions {
        uuid id PK
        uuid assignment_id FK
        uuid student_id FK
        text source_code
        varchar language
        int attempt_number
        varchar status
        timestamptz submitted_at_utc
        bool is_late
    }
    execution_jobs {
        uuid id PK
        uuid submission_id FK
        varchar status
        varchar external_token
        int retry_count
        timestamptz started_at_utc
        timestamptz finished_at_utc
        varchar error_message
    }
    execution_results {
        uuid id PK
        uuid execution_job_id FK
        uuid test_case_id FK
        varchar status
        text actual_output
        text error_output
        int execution_time_ms
        int memory_used_kb
    }
    grades {
        uuid id PK
        uuid submission_id FK, UK
        numeric auto_score
        numeric max_score
        int passed_tests
        int total_tests
        numeric override_score
        varchar teacher_comment
        uuid graded_by_id FK
        timestamptz graded_at_utc
    }
    ai_feedback {
        uuid id PK
        uuid submission_id FK
        varchar provider
        varchar model
        varchar language
        text explanation
        text suggestions
        int prompt_tokens
        int completion_tokens
    }
    notifications {
        uuid id PK
        uuid user_id FK
        varchar type
        varchar title
        varchar message
        varchar link
        timestamptz read_at_utc
    }
    refresh_tokens {
        uuid id PK
        uuid user_id FK
        varchar token_hash UK
        timestamptz expires_at_utc
        varchar created_by_ip
        timestamptz revoked_at_utc
        varchar revoked_by_ip
        varchar revoked_reason
        varchar replaced_by_token_hash
    }
    activity_logs {
        uuid id PK
        uuid user_id FK
        varchar action
        varchar entity_name
        uuid entity_id
        jsonb details
        varchar ip_address
        varchar user_agent
    }
```

Har bir jadvalda (`roles`dan tashqari) `created_at_utc` va `updated_at_utc` ustunlari ham bor
(diagrammada qisqalik uchun ko'rsatilmagan). `updated_at_utc` `AuditableEntityInterceptor` orqali avtomatik to'ldiriladi.

## Muhim qoidalar

- **Unikal cheklovlar:** `users.normalized_email`, `groups.name`, `subjects.code`,
  `group_members(group_id, user_id)`, `enrollments(subject_id, student_id)`,
  `assignment_groups(assignment_id, group_id)`, `submissions(assignment_id, student_id, attempt_number)`,
  `execution_results(execution_job_id, test_case_id)`, `grades.submission_id`, `refresh_tokens.token_hash`.
- **Audit:** har bir yuborish alohida `submissions` qatori (urinish raqami bilan). Talaba yoki
  topshiriq yaratuvchisini o'chirish `RESTRICT` bilan to'siladi, `activity_logs` esa foydalanuvchi
  o'chirilsa ham qoladi (`SET NULL`).
- **Yashirin testlar:** `test_cases.is_hidden = true` bo'lgan testlar talabaga va AI provayderiga yuborilmaydi.
- **Baho:** `grades.auto_score` faqat test natijalaridan hisoblanadi; o'qituvchi `override_score` va izoh qo'yishi mumkin. AI bahoga ta'sir qilmaydi.
- **Refresh token:** bazada tokenning o'zi emas, faqat SHA-256 xeshi saqlanadi.
- **Enum ustunlar** (`status`, `language`, `type`) bazada matn sifatida saqlanadi, shuning uchun SQL'da o'qish oson.
- **CHECK cheklovlari:** `max_score > 0`, `weight > 0`, `attempt_number > 0`, `0 <= auto_score <= max_score` va boshqalar.

## Migratsiyalar bilan ishlash

Barcha buyruqlar `backend` papkasida bajariladi. `dotnet-ef` vositasi loyiha ichida (`backend/dotnet-tools.json`) qayd etilgan:

```powershell
cd backend
dotnet tool restore
```

Bazani oxirgi migratsiyagacha yangilash:

```powershell
dotnet ef database update -p EduCheck.Infrastructure -s EduCheck.API
```

Development muhitida bu shart emas: `appsettings.Development.json` dagi
`Database:ApplyMigrationsOnStartup = true` sababli API ishga tushganda migratsiyalar o'zi qo'llanadi.
Production'da bu sozlama `false`, migratsiya joylashtirish (deploy) bosqichida alohida bajariladi.

Entity o'zgarganda yangi migratsiya qo'shish:

```powershell
dotnet ef migrations add <MigratsiyaNomi> -p EduCheck.Infrastructure -s EduCheck.API -o Persistence/Migrations
```

Production uchun SQL skript olish (idempotent):

```powershell
dotnet ef migrations script --idempotent -p EduCheck.Infrastructure -s EduCheck.API -o migrate.sql
```

`EduCheck.Tests/Persistence/DbModelTests` testi model o'zgarib, migratsiya qo'shilmay qolsa yiqiladi.
