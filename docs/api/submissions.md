# Talaba kabineti va yechim yuborish (6-hafta)

## Talaba endpointlari (`StudentOnly` siyosati)

| Metod | Yo'l | Vazifasi |
|---|---|---|
| GET | `/api/v1/student/assignments` | Talabaga berilgan topshiriqlar (urinishlar soni, eng yaxshi ball, oxirgi holat) |
| GET | `/api/v1/student/assignments/{id}` | Shart, limitlar, **faqat ochiq** namunaviy testlar, yashirin testlar soni, yuborish mumkinmi |
| GET | `/api/v1/student/assignments/{id}/submissions` | O'z urinishlari |
| POST | `/api/v1/student/assignments/{id}/submissions` | `{ "sourceCode": "..." }` — yechim yuborish (201) |

Topshiriq talabaga ko'rinadi, agar u `Published` yoki `Closed` bo'lsa va talaba a'zo bo'lgan guruhga berilgan bo'lsa.
Aks holda **404** (topshiriq borligi ham oshkor qilinmaydi). Talaba bir nechta guruhda bo'lsa, eng kech muddat amal qiladi.

### Yuborish qoidalari (aks holda 400)

- topshiriq `Published` (yopilmagan);
- muddat o'tmagan;
- urinishlar soni tugamagan (`maxAttempts`, 0 = cheksiz);
- oldingi yuborishdan kamida **10 soniya** o'tgan;
- kod bo'sh emas va 64 KB dan oshmaydi.

Har bir yuborish alohida urinish (`attempt_number`) sifatida saqlanadi va `execution_jobs` navbatiga `Queued` holatida
qo'yiladi. Kod API jarayonida bajarilmaydi: uni fon ishlovchisi Judge0 orqali tekshiradi ([judge0.md](../architecture/judge0.md)).
Bir vaqtda kelgan ikki so'rov bir xil urinish raqamini olsa, unikal indeks ikkinchisini **409** bilan rad etadi.

Birinchi urinishdan keyin topshiriq testlari qulflanadi (o'qituvchi o'zgartira olmaydi).

## Urinishni ko'rish

| Metod | Yo'l | Kim |
|---|---|---|
| GET | `/api/v1/submissions/{id}` | Urinish egasi (talaba), fan o'qituvchisi, Admin |
| GET | `/api/v1/assignments/{id}/submissions` | Fan o'qituvchisi, Admin: barcha urinishlar ro'yxati |

Javobda kod, holat, baho va test natijalari bor. **Talabaga yashirin testlarning kirish, kutilgan va haqiqiy chiqishi
qaytarilmaydi** (`null`), faqat holati (o'tdi/o'tmadi) va vaqti.

## AI tushuntirishi (8-hafta)

| Metod | Yo'l | Kim |
|---|---|---|
| GET | `/api/v1/submissions/{id}/ai-feedback` | Urinish egasi, fan o'qituvchisi, Admin |
| POST | `/api/v1/submissions/{id}/ai-feedback` | Xuddi shular. Body: `{ "language": "uz" \| "ru" \| "en" }`, javob **202** |

GET javobi: `enabled`, `canRequest`, `cannotRequestReason`, `remainingToday`, `items[]` (`status`: Pending, Running,
Ready, Failed; `explanation`, `suggestions[]`). So'rov faqat tekshirilgan (`Completed`) urinish uchun qabul qilinadi;
oldingi so'rov tayyorlanayotgan bo'lsa yoki limit tugagan bo'lsa **409**, AI sozlanmagan bo'lsa **503**.
Batafsil: [ai-assistant.md](../architecture/ai-assistant.md).

## Frontend

- `/student/assignments` — topshiriqlar kartochkalari (faol / hammasi).
- `/student/assignments/:id` — chapda shart va namunaviy testlar, o'ngda **Monaco Editor** (VS Code muharriri).
  Yozilgan kod brauzerda qoralama sifatida saqlanadi. Urinish tekshirilayotganda ro'yxat har 3 soniyada yangilanadi.
- `/submissions/:id` — urinish tafsilotlari (talaba va o'qituvchi uchun umumiy sahifa) va "AI yordamchi" paneli.
- O'qituvchining topshiriq sahifasida "Urinishlar" bo'limi.

Monaco CDN'dan emas, loyihaning o'zidan yuklanadi (internetsiz ishlaydi) va alohida chunk sifatida faqat muharrir
ochilganda yuklanadi.
