# Autentifikatsiya va ruxsatlar

## Umumiy sxema

1. `POST /api/v1/auth/login` → `accessToken` (JWT, 15 daqiqa) va `refreshToken` (7 kun).
2. Har bir himoyalangan so'rovda sarlavha: `Authorization: Bearer <accessToken>`.
3. Access token muddati tugaganda `POST /api/v1/auth/refresh` ga `refreshToken` yuboriladi va **yangi juftlik** olinadi.
   Eski refresh token shu zahoti bekor qilinadi (rotation).
4. `POST /api/v1/auth/logout` refresh tokenni bekor qiladi. Access token qisqa muddatli, u o'z vaqti tugaguncha amal qiladi.

## Endpointlar

| Metod | Yo'l | Kim | Vazifasi |
|---|---|---|---|
| POST | `/api/v1/auth/register` | Hamma | Talaba sifatida ro'yxatdan o'tish |
| POST | `/api/v1/auth/login` | Hamma | Kirish, tokenlar olish |
| POST | `/api/v1/auth/refresh` | Hamma (refresh token bilan) | Tokenlarni yangilash |
| POST | `/api/v1/auth/logout` | Kirgan foydalanuvchi | Chiqish |
| GET | `/api/v1/auth/me` | Kirgan foydalanuvchi | O'z ma'lumotlari |
| GET | `/api/v1/users` | Admin | Foydalanuvchilar ro'yxati (`role`, `search`, `isActive`, `page`, `pageSize`) |
| POST | `/api/v1/users` | Admin | Istalgan roldagi foydalanuvchi yaratish (masalan, o'qituvchi) |
| GET | `/api/v1/users/{id}` | Admin yoki shu foydalanuvchining o'zi | Profil |
| PUT | `/api/v1/users/{id}/role` | Admin | Rolni o'zgartirish (foydalanuvchi qayta kirishi kerak) |
| PUT | `/api/v1/users/{id}/status` | Admin | Bloklash / faollashtirish |
| GET | `/api/v1/users/students` | O'qituvchi, Admin | Faol talabalarni qidirish (guruhga qo'shish uchun) |

Fanlar, guruhlar va topshiriqlar: [teaching.md](teaching.md).

## Rollar va siyosatlar

Rollar: `Admin`, `Teacher`, `Student`. O'zi ro'yxatdan o'tgan foydalanuvchi har doim `Student`.

| Siyosat (`Policies`) | Shart |
|---|---|
| `AdminOnly` | Rol = Admin |
| `TeacherOrAdmin` | Rol = Teacher yoki Admin |
| `OwnerOrAdmin` | Resurs egasi (`IOwnedResource.OwnerId` = tokendagi `sub`) yoki Admin |

Resurs egasini tekshirish controllerda shunday ishlatiladi:

```csharp
var result = await authorization.AuthorizeAsync(User, submission, Policies.OwnerOrAdmin);
if (!result.Succeeded) return Forbid();
```

`IOwnedResource` ni `User`, `Subject`, `Assignment`, `Submission`, `Notification` entitylari amalga oshiradi,
shuning uchun keyingi haftalarda (topshiriqlar, urinishlar) xuddi shu siyosat qayta ishlatiladi.

## Xavfsizlik choralari

- **Parollar:** ASP.NET Core Identity `PasswordHasher` (PBKDF2-HMAC-SHA512, 100 000 iteratsiya, alohida salt).
  Parol kamida 8 belgi, harf va raqam bilan.
- **Refresh token:** 64 bayt tasodifiy qiymat; bazada faqat SHA-256 xeshi saqlanadi.
- **Qayta ishlatishni aniqlash:** bekor qilingan refresh token qayta yuborilsa, foydalanuvchining barcha faol
  refresh tokenlari bekor qilinadi (token o'g'irlangan bo'lishi mumkin).
- **Parallel so'rovlar:** `refresh_tokens.xmin` orqali optimistik bloklash: bitta token bilan faqat bitta yangilash muvaffaqiyatli.
- **Bloklash:** ketma-ket 5 ta noto'g'ri paroldan keyin hisob 15 daqiqaga bloklanadi.
- **Rate limiting:** login/register/refresh uchun IP bo'yicha daqiqasiga 10 ta so'rov (Development'da 30).
- **Audit:** kirish, chiqish, ro'yxatdan o'tish, muvaffaqiyatsiz urinish, rol o'zgarishi `activity_logs` jadvaliga yoziladi.
- **Maxfiy qiymatlar:** `Jwt:SigningKey` va `Seed:AdminPassword` repozitoriyda yo'q. Development'da `dotnet user-secrets`,
  production'da `Jwt__SigningKey` muhit o'zgaruvchisi.

## Token tarkibi (claimlar)

| Claim | Qiymat |
|---|---|
| `sub` | Foydalanuvchi ID (GUID) |
| `email` | Email |
| `name` | Ism familiya |
| `role` | `Admin` / `Teacher` / `Student` |
| `jti` | Token ID |
