# Analitika, kod o'xshashligi, gamifikatsiya va kalendar

Barcha yo'llar `/api/v1` ostida. Sanalar UTC ISO-8601.

## Kengaytirilgan analitika

`GET /statistics/analytics?groupId=&subjectId=` — o'qituvchi (faqat o'z fanlari) va administrator (hammasi).

Har bir talabaning topshiriq bo'yicha **eng yuqori ballli urinishi** hisobga olinadi (statistika bilan bir xil qoida).

| Maydon | Ma'nosi |
|---|---|
| `summary` | topshiriqlar, talabalar, urinishlar soni, o'rtacha foiz, bajarilish foizi (talaba-topshiriq juftliklaridan) |
| `topics[]` | mavzu (`Assignment.Topic`, `null` = ko'rsatilmagan), o'rtacha foiz, yiqilgan testlar soni va ulushi, eng ko'p uchragan xato. Eng past natijali mavzu birinchi |
| `assignments[]` | o'qituvchi belgilagan qiyinlik va **natija bo'yicha** qiyinlik (o'rtacha ≥ 75% oson, ≥ 50% o'rta, aks holda qiyin), to'liq ball ulushi, o'rtacha urinishlar |
| `hardestTests[]` | eng past o'tish foizli 10 ta test (yashirinlar ham) |
| `groups[]` | guruh bo'yicha o'rtacha foiz, bajarilish va to'liq ballar soni |

Mavzu topshiriq yaratish/tahrirlash formasidagi ixtiyoriy **"Mavzu"** maydoni (`SaveAssignmentRequest.topic`, ≤ 100 belgi).

## Kod o'xshashligini aniqlash

| So'rov | Ma'nosi |
|---|---|
| `GET /assignments/{id}/similarity?minSimilarity=60` | o'xshash yechimlar juftliklari (foizda, standart 60, ko'pi bilan 200 juftlik) |
| `GET /assignments/{id}/similarity/compare?first={submissionId}&second={submissionId}` | ikki yechim manba kodi va mos kelgan qatorlar oraliqlari |

Faqat fan o'qituvchisi va administrator. Algoritm (`EduCheck.Application/Similarity/CodeFingerprint.cs`):

1. Izohlar va bo'shliqlar olib tashlanadi; o'zgaruvchi nomlari `I`, sonlar `N`, satrlar `S` ga almashtiriladi.
   Shuning uchun nomlarni o'zgartirish yoki izoh qo'shish o'xshashlikni yashirmaydi.
2. 5 tokenli k-gramlardan xesh olinadi va 4 talik oynadan eng kichigi tanlanadi (MOSS uslubidagi *winnowing*).
3. O'xshashlik = umumiy barmoq izlari / barcha barmoq izlari (Jaccard). ≥ 85% — "yuqori", qolganlari "o'rta".

Har bir talabaning **oxirgi urinishi** solishtiriladi; 15 tokendan qisqa yechimlar o'tkazib yuboriladi
(qisqa masalalarda yechimlar tabiiy ravishda bir xil bo'ladi).

> Natija **avtomatik ayblov emas**: u faqat o'qituvchi tekshiruvi uchun signal. Talabaga ko'rsatilmaydi,
> ballga ta'sir qilmaydi va hech qanday avtomatik jazo yo'q.

## Gamifikatsiya

`GET /gamification/me` — talaba. Yutuqlar mavjud urinish va baholardan har safar hisoblanadi (alohida jadval yo'q),
shuning uchun o'qituvchi bahoni o'zgartirsa, XP ham yangilanadi.

XP (har bir topshiriq uchun eng yaxshi urinish bo'yicha, 0 balli topshiriq bajarilgan hisoblanmaydi):

| Qoida | XP |
|---|---|
| ball foizi | 0–100 |
| to'liq ball | +25 (o'rta qiyinlik yana +10, qiyin +25) |
| birinchi urinishda to'liq ball | +15 |
| muddatida topshirilgan (ball > 0) | +10 |

Daraja `L` uchun kerakli XP: `50·L·(L−1)` → 0, 100, 300, 600, 1000, ... Nishonlar: `first_steps`, `first_full_score`,
`persistent` (5), `perfectionist` (5), `first_try` (3), `punctual` (5), `hard_nut`, `never_give_up`, `active_days` (7),
`marathoner` (15). Nomlari frontendda uch tilda tarjima qilinadi.

## Dars va topshiriqlar kalendari

| So'rov | Kim | Ma'nosi |
|---|---|---|
| `GET /calendar?from=&to=` | kirgan foydalanuvchi | muddatlar va hodisalar (standart: joriy oy, ko'pi bilan 100 kun) |
| `POST /calendar/events` | kirgan foydalanuvchi | hodisa yaratish (`Lesson`, `Exam`, `Reminder`, `Other`) |
| `PUT /calendar/events/{id}`, `DELETE /calendar/events/{id}` | yaratuvchi yoki Admin | o'zgartirish / o'chirish |

- **Muddatlar** alohida saqlanmaydi, topshiriqlardan olinadi: talabaga o'ziga berilganlari (`completed` — yechim
  yuborilganmi), o'qituvchiga o'z fanlaridagilari (guruhga alohida muddat bo'lsa, u ham).
- **Guruh hodisasi** (`groupId`) guruh a'zolari va kuratoriga ko'rinadi; uni faqat o'qituvchi yoki administrator yaratadi.
  **Shaxsiy hodisa** (`groupId = null`) faqat yaratuvchiga ko'rinadi — talaba faqat shunday hodisa yarata oladi.
- **Eslatmalar**: hodisa boshlanishidan 24 soat oldin `ReminderWorker` guruh a'zolari va yaratuvchiga bir martalik
  `EventReminder` bildirishnomasini yuboradi (vaqt o'zgartirilsa, eslatma qayta yuboriladi).
