# Statistika, reyting, eksport, bildirishnomalar va til (9-hafta)

## Statistika

| Metod | Yo'l | Kim | Tavsif |
|---|---|---|---|
| GET | `/api/v1/statistics/overview` | Admin | Umumiy ko'rsatkichlar va 14 kunlik urinishlar. Redis'da 60 soniya keshlanadi |
| GET | `/api/v1/statistics/me` | Talaba | O'z natijalari, fanlar bo'yicha foiz va guruhdagi o'rni |
| GET | `/api/v1/statistics/assignments/{id}` | Fan o'qituvchisi, Admin | O'rtacha/mediana/eng yuqori/eng past ball, taqsimot, testlar bo'yicha o'tish foizi, xato turlari |
| GET | `/api/v1/statistics/assignments/{id}/grades` | Fan o'qituvchisi, Admin | Baholar varag'i: har bir talaba, urinishlar soni, eng yuqori ball |
| GET | `/api/v1/statistics/assignments/{id}/grades/export?format=xlsx\|pdf` | Fan o'qituvchisi, Admin | Baholar varag'i fayl ko'rinishida |
| GET | `/api/v1/statistics/groups/{id}/rating?subjectId=` | O'qituvchi, Admin | Guruh reytingi |
| GET | `/api/v1/statistics/groups/{id}/rating/export?format=xlsx\|pdf&subjectId=` | O'qituvchi, Admin | Reyting fayl ko'rinishida |

### Hisoblash qoidalari

- Har bir talaba uchun topshiriq bo'yicha **eng yuqori ballli urinish** olinadi. O'qituvchi qo'lda qo'ygan ball
  avtomatik balldan ustun.
- Reyting: jami ball (kamayish tartibida), keyin bajarilgan topshiriqlar soni. Teng natijalilar bir xil o'rinni
  egallaydi (1, 1, 3, ...).
- Reytingga faqat e'lon qilingan va yopilgan topshiriqlar kiradi. O'qituvchi faqat **o'z fanlaridagi** topshiriqlarni
  ko'radi; administrator hammasini.
- Talabaga boshqa talabalarning ismi va bali ko'rsatilmaydi, faqat o'z o'rni ("25 talabadan 3-o'rin").

### Eksport

- Excel: [ClosedXML](https://github.com/ClosedXML/ClosedXML) (MIT). Sarlavha, filtr, muzlatilgan sarlavha qatori.
- PDF: [QuestPDF](https://www.questpdf.com/) Community litsenziyasi (ta'lim muassasalari va yillik daromadi 1 mln
  dollardan kam tashkilotlar uchun bepul). Ustunlar ko'p bo'lsa sahifa albom (landscape) holatida.

## Bildirishnomalar

| Metod | Yo'l | Tavsif |
|---|---|---|
| GET | `/api/v1/notifications?page=1&pageSize=20&unreadOnly=false` | O'z bildirishnomalari (`items`, `total`, `unreadCount`) |
| GET | `/api/v1/notifications/unread-count` | O'qilmaganlar soni (yuqori paneldagi qo'ng'iroqcha) |
| POST | `/api/v1/notifications/{id}/read` | O'qilgan deb belgilash (**204**). Boshqa foydalanuvchiniki bo'lsa **404** |
| POST | `/api/v1/notifications/read-all` | Hammasini o'qilgan deb belgilash |

Turlari: `AssignmentPublished`, `SubmissionGraded`, `FeedbackReady`, `DeadlineReminder`, `System`.

## Interfeys tili

| Metod | Yo'l | Tavsif |
|---|---|---|
| PUT | `/api/v1/auth/me/language` | `{ "language": "uz" \| "ru" \| "en" }`. Til profilda saqlanadi (`users.preferred_language`) |

`/auth/me` va login javobidagi `user.preferredLanguage` maydoni frontendda tilni tanlaydi, shuning uchun til boshqa
qurilmada ham saqlanadi.
