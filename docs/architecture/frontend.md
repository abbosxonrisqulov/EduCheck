# Frontend tuzilmasi (4-hafta)

React 19 + TypeScript + Vite. Marshrutlash: React Router, HTTP: Axios.

```
src/
├── App.tsx                  marshrutlar (rollar bo'yicha himoyalangan)
├── components/              RequireAuth, umumiy UI (Modal, Field, Alert, Badge, ConfirmDialog…)
├── layouts/                 AuthLayout (login/ro'yxat), DashboardLayout (yon menyu + yuqori panel)
├── pages/
│   ├── auth/                LoginPage, RegisterPage
│   ├── admin/               UsersPage
│   └── teacher/             Subjects, Groups, GroupDetails, Assignments, AssignmentEdit, TestCasesSection
├── services/                apiClient (axios + token yangilash), auth/users/teaching servislari
├── store/                   AuthProvider (joriy foydalanuvchi, login/logout)
├── hooks/                   useAuth, useAsync (yuklash/xato holati), useDebounce
├── types/                   backend DTO turlari, o'zbekcha yorliqlar
└── utils/                   forma validatsiyasi, sana formatlash
```

## Autentifikatsiya

- Login javobidagi **access token faqat xotirada**, **refresh token `localStorage`da** saqlanadi.
- Sahifa yangilanganda `AuthProvider` refresh token orqali sessiyani tiklaydi.
- So'rov **401** olsa, `apiClient` bir marta `/auth/refresh` chaqiradi va so'rovni qaytaradi. Bir vaqtda kelgan
  bir nechta 401 uchun refresh **bitta** yuboriladi (backend token rotation qiladi, ikkinchi refresh sessiyani bekor qilardi).
- Refresh ham ishlamasa, foydalanuvchi login sahifasiga qaytariladi.

## Marshrutlar va rollar

| Yo'l | Rol |
|---|---|
| `/login`, `/register` | Kirmaganlar |
| `/` | Hamma (rolga qarab bosh sahifa) |
| `/admin/users` | Admin |
| `/teacher/subjects`, `/teacher/groups[/:id]`, `/teacher/assignments[/new | /:id]` | O'qituvchi, Admin |

Frontenddagi tekshiruv faqat qulaylik uchun: haqiqiy ruxsat backendda tekshiriladi.

## Forma validatsiyasi

`utils/validation.ts` dagi qoidalar backend DataAnnotations bilan bir xil (parol, email, uzunliklar, son oraliqlari).
Server qaytargan xato (`ProblemDetails.detail` yoki `errors`) formaning tepasida ko'rsatiladi.

## Moslashuvchan dizayn

900px dan tor ekranda yon menyu ☰ tugmasi orqali ochiladi, 600px dan tor ekranda jadval qatorlari kartochkaga aylanadi.

## Keyingi haftalar

- 6-hafta: talaba kabineti, Monaco Editor.
- 9-hafta: matnlar `i18next` ga ko'chiriladi (hozir o'zbekcha matnlar komponentlar ichida, `types/labels.ts`).
- 10-hafta: Vitest bilan frontend testlari.


## Ko'p tillilik (9-hafta)

- [i18next](https://www.i18next.com/) + `react-i18next`. Tillar: **o'zbekcha (standart)**, ruscha, inglizcha.
- Tarjimalar: `src/i18n/locales/{uz,ru,en}.ts`. `uz.ts` asosiy fayl, `ru.ts` va `en.ts` uning turiga
  (`Translation`) mos bo'lishi shart: kalit tushib qolsa TypeScript xato beradi.
- Kirishdan oldin til brauzerda (`localStorage`), kirgandan keyin foydalanuvchi profilida (`PUT /auth/me/language`)
  saqlanadi va boshqa qurilmada ham qo'llanadi.
- Enum yorliqlari (`types/labels.ts`) Proxy orqali joriy tilda qaytariladi.
- Tarjima qilingan sahifalar: kirish/ro'yxatdan o'tish, bosh sahifa, menyu, talaba kabineti (topshiriqlar, yechish,
  sinab ko'rish, urinish tafsilotlari, AI paneli, natijalar), bildirishnomalar, statistika.
- O'qituvchi/administrator boshqaruv formalari (fanlar, guruhlar, topshiriq muharriri, foydalanuvchilar) va server
  xabarlari (xatolar, bildirishnoma matni) hozircha o'zbekcha.

## Statistika sahifalari

- `/student/results` — talabaning natijalari va guruhdagi o'rni.
- `/teacher/statistics` — administrator uchun umumiy ko'rsatkichlar, guruh reytingi va topshiriq statistikasi;
  Excel/PDF eksport tugmalari. Tanlangan guruh/topshiriq URL'da (`?group=&assignment=`) saqlanadi.
- `/notifications` — bildirishnomalar; yuqori paneldagi 🔔 o'qilmaganlar sonini har 30 soniyada yangilaydi.
- Diagrammalar tashqi kutubxonasiz, sof CSS bilan chiziladi (bundle hajmi oshmaydi).
