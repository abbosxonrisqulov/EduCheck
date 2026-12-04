# Testlash (10-hafta)

## Ishga tushirish

```bash
# Backend: unit + integratsion testlar (Docker va PostgreSQL shart emas, InMemory baza va soxta Judge0/AI)
cd backend && dotnet test

# Frontend: Vitest + Testing Library (jsdom)
cd frontend && npm test
```

## Natijalar (2026-12-04)

| To'plam | Testlar | Natija |
|---|---|---|
| Backend (xUnit) | 106 | ✅ hammasi o'tdi (~18 s) |
| Frontend (Vitest) | 20 | ✅ hammasi o'tdi (~1.5 s) |
| Frontend lint (oxlint) va TypeScript | — | ✅ xatosiz |

### Backend testlari bo'limlar bo'yicha

| Bo'lim | Soni | Nimani tekshiradi |
|---|---|---|
| Architecture | 2 | Clean Architecture qatlamlari bog'liqligi |
| Persistence | 2 | EF Core modeli, snake_case, indekslar |
| Auth | 12 | Ro'yxatdan o'tish, login, bloklash, refresh rotatsiyasi, rollar |
| Grading | 31 | Chiqishni solishtirish, ball hisoblash, Judge0 holatlari, AI adapter (OpenAI/Gemini/Ollama) |
| Teaching | 40 | Fanlar, guruhlar, topshiriqlar, yuborish, baholash, AI, bildirishnomalar, statistika, eksport, kechikish, resurs limitlari |
| Security | 17 | Har bir endpointda ruxsat, tokensiz va soxta token, xavfsizlik sarlavhalari, 413, bloklangan foydalanuvchi, audit jurnali, rate limit (429) |
| Api | 2 | Health va readiness |

### Talab qilingan holatlar

| Holat | Test |
|---|---|
| Noto'g'ri kod | `PartialAndCompileErrors_AreScoredDeterministically`, `ResourceLimitsAndBrokenCode_GetZeroAndCorrectStatus(compile-error, runtime-error)` |
| Ruxsatsiz kirish | `ProtectedEndpoints_RequireToken`, `InvalidOrTamperedToken_IsRejected`, `OtherStudentsAndTeachers_CannotSeeSubmission`, `EveryEndpoint_DeclaresAuthorization_...` |
| Kechikkan topshiriq | `LateSubmission_IsRejectedAfterDeadline` |
| Resurs limitlari | `ResourceLimitsAndBrokenCode_GetZeroAndCorrectStatus(tle, mle)`, `OversizedBody_IsRejectedWith413`, `Login_IsRateLimitedPerIp_WithRetryAfter`, AI limitlari |
| Yashirin testlar sizmasligi | `CorrectSolution_GetsFullScore_AndHiddenDataStaysHidden`, `AiFeedback_OnlyAfterGrading_AndNeverSeesHiddenTests`, `PromptBuilder_StripsHiddenData_...` |
| Sandbox ishlamay qolishi | `SandboxDown_RetriesThenFails_AndTeacherCanRegrade`, `AiFeedback_ProviderDown_RetriesThenFails_...` |

### Frontend testlari

| Fayl | Nimani tekshiradi |
|---|---|
| `utils/validation.test.ts` | Forma qoidalari backend bilan bir xil, xabarlar joriy tilda |
| `utils/format.test.ts` | Sana/vaqt, statistika formatlari, faol topshiriq |
| `i18n/i18n.test.ts` | uz/ru/en kalitlari va o'zgaruvchilari mos, enum yorliqlari, tilni saqlash |
| `pages/auth/LoginPage.test.tsx` | Validatsiya, muvaffaqiyatli kirish, server xatosi |
| `pages/AiFeedbackPanel.test.tsx` | O'chiq AI, limit, AI javobi XSS'siz matn sifatida |

## Qo'lda (end-to-end) sinovlar

Har hafta oxirida haqiqiy PostgreSQL 16, Redis, Judge0 API'ga mos soxta server va OpenAI formatidagi soxta AI server bilan
Playwright orqali brauzerda sinaldi: administrator, o'qituvchi va talaba oqimlari, yuborish → avtomatik baho → AI
tushuntirishi → bildirishnoma, til almashtirish, statistika va Excel/PDF yuklab olish, zaxira olish va tiklash.
