# API ma'lumotnomasi

- Asosiy manzil: `https://<domen>/api/v1` (lokal: `http://localhost:5080/api/v1`).
- Format: JSON (`camelCase`), sanalar UTC ISO-8601. Xatolar [RFC 9457 ProblemDetails](https://www.rfc-editor.org/rfc/rfc9457) ko'rinishida.
- Avtorizatsiya: `Authorization: Bearer <accessToken>` ([auth.md](auth.md)).
- Interaktiv hujjat (faqat Development): `http://localhost:5080/swagger`.

## Endpointlar xaritasi

| Bo'lim | Yo'l | Kim | Batafsil |
|---|---|---|---|
| Autentifikatsiya | `POST /auth/register`, `/auth/login`, `/auth/refresh`, `/auth/logout`; `GET /auth/me`; `PUT /auth/me/language` | Hamma / kirgan foydalanuvchi | [auth.md](auth.md) |
| Foydalanuvchilar | `GET/POST /users`, `GET /users/{id}`, `PUT /users/{id}/role`, `PUT /users/{id}/status`, `GET /users/students` | Admin (students: o'qituvchi ham) | [auth.md](auth.md) |
| Fanlar | `GET/POST /subjects`, `GET/PUT/DELETE /subjects/{id}` | O'qituvchi, Admin | [teaching.md](teaching.md) |
| Guruhlar | `GET/POST /groups`, `GET/PUT/DELETE /groups/{id}`, `POST /groups/{id}/members`, `DELETE /groups/{id}/members/{userId}` | O'qituvchi, Admin | [teaching.md](teaching.md) |
| Topshiriqlar | `GET/POST /assignments`, `GET/PUT/DELETE /assignments/{id}`, `POST /assignments/{id}/publish`, `/close`, `/reopen`, `GET /assignments/{id}/submissions` | O'qituvchi, Admin | [teaching.md](teaching.md) |
| Test holatlari | `GET/POST /assignments/{id}/test-cases`, `PUT/DELETE /assignments/{id}/test-cases/{testCaseId}` | O'qituvchi, Admin | [teaching.md](teaching.md) |
| Talaba topshiriqlari | `GET /student/assignments`, `GET /student/assignments/{id}`, `GET /student/assignments/{id}/submissions`, `POST /student/assignments/{id}/run`, `POST /student/assignments/{id}/submissions` | Talaba | [submissions.md](submissions.md) |
| Urinishlar | `GET /submissions/{id}`, `PUT /submissions/{id}/grade`, `POST /submissions/{id}/regrade` | Egasi / o'qituvchi | [submissions.md](submissions.md) |
| AI izohi | `GET/POST /submissions/{id}/ai-feedback` | Egasi (POST), o'qituvchi (GET) | [ai-assistant.md](../architecture/ai-assistant.md) |
| Statistika | `GET /statistics/overview`, `/me`, `/assignments/{id}`, `/assignments/{id}/grades`, `/assignments/{id}/grades/export`, `/groups/{id}/rating`, `/groups/{id}/rating/export` | Rolga qarab | [statistics.md](statistics.md) |
| Kengaytirilgan analitika | `GET /statistics/analytics` | O'qituvchi, Admin | [features.md](features.md) |
| Kod o'xshashligi | `GET /assignments/{id}/similarity`, `GET /assignments/{id}/similarity/compare` | O'qituvchi, Admin | [features.md](features.md) |
| Gamifikatsiya | `GET /gamification/me` | Talaba | [features.md](features.md) |
| Kalendar | `GET /calendar`, `POST /calendar/events`, `PUT/DELETE /calendar/events/{id}` | Kirgan foydalanuvchi | [features.md](features.md) |
| Bildirishnomalar | `GET /notifications`, `GET /notifications/unread-count`, `POST /notifications/{id}/read`, `POST /notifications/read-all` | Kirgan foydalanuvchi | [statistics.md](statistics.md) |
| Audit jurnali | `GET /audit-logs` | Admin | [security](../security/README.md) |
| Holat | `GET /health`, `GET /health/ready` | Hamma | Postgres va Redis tekshiruvi |

## Umumiy javob kodlari

| Kod | Ma'nosi |
|---|---|
| 200 / 201 / 202 / 204 | Muvaffaqiyat (202: vazifa navbatga qo'yildi, masalan AI izohi) |
| 400 | Validatsiya xatosi: `errors` maydonida qaysi maydon noto'g'ri |
| 401 | Token yo'q, muddati o'tgan yoki foydalanuvchi bloklangan |
| 403 | Rol yoki egalik bo'yicha ruxsat yo'q |
| 404 | Obyekt topilmadi (yoki foydalanuvchiga ko'rinmaydi) |
| 409 | Holat ziddiyati (masalan, e'lon qilingan topshiriqni o'chirish) |
| 413 | So'rov tanasi `Security:MaxRequestBodyKb` dan katta |
| 429 | So'rov limiti. `Retry-After` sarlavhasida kutish soniyasi |
| 503 | Judge0 yoki AI provayderi vaqtincha ishlamayapti |

## Namuna: to'liq oqim (curl)

```bash
B=https://educheck.example.uz/api/v1
T=$(curl -s -X POST $B/auth/login -H 'Content-Type: application/json' \
      -d '{"email":"teacher@x.uz","password":"..."}' | jq -r .accessToken)

# Topshiriq va testlar
AS=$(curl -s -X POST $B/assignments -H "Authorization: Bearer $T" -H 'Content-Type: application/json' -d '{
  "subjectId":"...","title":"Yig‘indi","description":"Ikki sonni qo‘shing","language":"Python","difficulty":"Easy",
  "dueAtUtc":"2026-12-20T18:00:00Z","maxScore":100,"maxAttempts":0,"timeLimitMs":2000,"memoryLimitKb":131072,
  "groupIds":["..."]}' | jq -r .id)
curl -s -X POST $B/assignments/$AS/test-cases -H "Authorization: Bearer $T" -H 'Content-Type: application/json' \
     -d '{"input":"1 2","expectedOutput":"3","isHidden":false,"weight":1}'
curl -s -X POST $B/assignments/$AS/publish -H "Authorization: Bearer $T"

# Talaba yuboradi va natijani oladi
S=...   # talaba tokeni
SUB=$(curl -s -X POST $B/student/assignments/$AS/submissions -H "Authorization: Bearer $S" \
      -H 'Content-Type: application/json' -d '{"sourceCode":"a,b=map(int,input().split())\nprint(a+b)"}' | jq -r .id)
curl -s $B/submissions/$SUB -H "Authorization: Bearer $S" | jq '{status, score: .grade.finalScore}'
```
