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
