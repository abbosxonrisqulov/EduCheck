# Fanlar, guruhlar, topshiriqlar va test holatlari (5-hafta)

Barcha endpointlar `Authorization: Bearer <accessToken>` talab qiladi va faqat **O'qituvchi** yoki **Admin** uchun ochiq
(`TeacherOrAdmin` siyosati). Talaba bu endpointlarga murojaat qilsa **403** oladi: talaba uchun alohida, yashirin
testlarsiz endpointlar 6-haftada qo'shiladi.

## Ruxsatlar

| Resurs | Ko'rish | O'zgartirish |
|---|---|---|
| Fan | O'qituvchi: faqat o'z fanlari. Admin: hammasi | Fan o'qituvchisi yoki Admin |
| Guruh | Barcha o'qituvchilar (topshiriq berish uchun) | Guruh kuratori yoki Admin |
| Topshiriq va testlar | Fan o'qituvchisi yoki Admin | Fan o'qituvchisi yoki Admin |

- O'qituvchi yaratgan fan avtomatik unga biriktiriladi; Admin fan yaratganda `teacherId` ni tanlashi shart.
- O'qituvchi yaratgan guruhning kuratori o'sha o'qituvchi bo'ladi; kuratorni faqat Admin o'zgartiradi.
- Ruxsat servis qatlamida tekshiriladi (`Actor` = tokendagi foydalanuvchi va rol), shuning uchun boshqa o'qituvchining
  fani/topshirig'iga ID orqali ham kirib bo'lmaydi (**403**).

## Endpointlar

### Fanlar `/api/v1/subjects`

| Metod | Yo'l | Vazifasi |
|---|---|---|
| GET | `/subjects` | Ro'yxat (topshiriqlar soni bilan) |
| GET | `/subjects/{id}` | Bitta fan |
| POST | `/subjects` | Yaratish: `{ name, code, description?, teacherId? }`. Kod katta harflarga o'tkaziladi va unikal (**409**) |
| PUT | `/subjects/{id}` | Tahrirlash |
| DELETE | `/subjects/{id}` | O'chirish. Fanda topshiriq bo'lsa **409** |

### Guruhlar `/api/v1/groups`

| Metod | Yo'l | Vazifasi |
|---|---|---|
| GET | `/groups` | Ro'yxat (talabalar soni, kurator) |
| GET | `/groups/{id}` | Guruh va talabalari |
| POST | `/groups` | Yaratish: `{ name, description?, academicYear?, curatorId? }`. Nom unikal (katta-kichik harf farqsiz) |
| PUT | `/groups/{id}` | Tahrirlash |
| DELETE | `/groups/{id}` | O'chirish (talabalar hisoblari qoladi, a'zolik va biriktirishlar o'chadi) |
| POST | `/groups/{id}/members` | Talabalar qo'shish: `{ studentIds: [...] }`. Faqat faol talabalar (**400**), takroriylar o'tkazib yuboriladi |
| DELETE | `/groups/{id}/members/{userId}` | Talabani guruhdan chiqarish |

Guruhga qo'shish uchun talaba qidirish: `GET /api/v1/users/students?search=ali&limit=20` (O'qituvchi yoki Admin).

### Topshiriqlar `/api/v1/assignments`

| Metod | Yo'l | Vazifasi |
|---|---|---|
| GET | `/assignments?subjectId=&status=` | Ro'yxat (testlar soni, guruhlar) |
| GET | `/assignments/{id}` | Bitta topshiriq |
| POST | `/assignments` | Yaratish (har doim `Draft`) |
| PUT | `/assignments/{id}` | Tahrirlash, guruhlar ro'yxati to'liq almashtiriladi |
| DELETE | `/assignments/{id}` | Faqat `Draft` va yechimsiz topshiriq (**409**) |
| POST | `/assignments/{id}/publish` | E'lon qilish |
| POST | `/assignments/{id}/close` | Yopish (yangi yechim qabul qilinmaydi) |
| POST | `/assignments/{id}/reopen` | Qayta ochish (muddat kelajakda bo'lishi kerak) |

Topshiriq maydonlari:

```json
{
  "subjectId": "…",
  "title": "Ikki son yig'indisi",
  "description": "a va b ni o'qib, a+b ni chiqaring.",
  "language": "Python",          // Python | CSharp | Cpp | Java | JavaScript | Pascal
  "difficulty": "Easy",          // Easy | Medium | Hard
  "dueAtUtc": "2027-01-10T18:00:00Z",
  "maxScore": 100,               // 1..1000
  "maxAttempts": 0,              // 0 = cheksiz, 0..100
  "timeLimitMs": 2000,           // 100..10000 (Judge0 CPU limiti)
  "memoryLimitKb": 131072,       // 16 MB..512 MB (Judge0 maksimumi)
  "groupIds": ["…"]
}
```

**Hayot sikli:** `Draft → Published → Closed → (reopen) Published`.

E'lon qilish shartlari (aks holda **400** va barcha sabablar bitta xabarda):

1. kamida bitta test holati bor;
2. kamida bitta test **ochiq** (talaba namunani ko'rib sinashi uchun);
3. kamida bitta guruhga biriktirilgan;
4. muddat kelajakda.

Boshqa qoidalar: e'lon qilingan topshiriqni boshqa fanga ko'chirib bo'lmaydi; yechim yuborilgandan keyin dasturlash
tilini o'zgartirib bo'lmaydi; e'lon qilingan topshiriqdan oxirgi guruhni olib tashlab bo'lmaydi.

### Test holatlari `/api/v1/assignments/{id}/test-cases`

| Metod | Yo'l | Vazifasi |
|---|---|---|
| GET | `/test-cases` | Barcha testlar, **yashirinlari ham** (faqat fan o'qituvchisi/Admin) |
| POST | `/test-cases` | `{ input, expectedOutput, isHidden, weight, orderIndex? }` |
| PUT | `/test-cases/{testCaseId}` | Tahrirlash |
| DELETE | `/test-cases/{testCaseId}` | O'chirish (e'lon qilingan topshiriqning oxirgi testini emas) |

- `weight` — test og'irligi; ball og'irlikka mutanosib taqsimlanadi (`maxScore * weight / jami weight`).
- `orderIndex` berilmasa, test oxiriga qo'shiladi.
- Windows qator oxirlari (`\r\n`) `\n` ga o'tkaziladi, natijani solishtirishda xalaqit bermasligi uchun.
- Bitta test kirishi/chiqishi 64 KB gacha, bitta topshiriqda 100 tagacha test.
- **Qulflash:** topshiriq yopilgan bo'lsa yoki unga yechim yuborilgan bo'lsa, testlarni o'zgartirib bo'lmaydi (**409**):
  aks holda bir xil kod turli vaqtda turli ball olardi.

## Administrator uchun qo'shimchalar

| Metod | Yo'l | Vazifasi |
|---|---|---|
| GET | `/api/v1/users?role=&search=&isActive=&page=&pageSize=` | Filtrlangan ro'yxat |
| PUT | `/api/v1/users/{id}/status` | `{ "isActive": false }` — bloklash (barcha sessiyalar tugatiladi) yoki faollashtirish |

## Audit

Har bir o'zgarish `activity_logs` jadvaliga yoziladi: `subject.*`, `group.*`, `assignment.*`, `test_case.*`,
`user.activated`, `user.deactivated`.

## Ma'lumotlar bazasi

`AssignmentDifficulty` migratsiyasi `assignments.difficulty` ustunini qo'shadi (`Easy | Medium | Hard`, eski
qatorlar uchun `Medium`). Development'da API ishga tushganda avtomatik qo'llanadi.
