# AI yordamchi va fon vazifalari (8-hafta)

## Maqsad

AI yordamchi talabaga **xatoni tushuntiradi va maslahat beradi**. U:

- **baho qo'ymaydi** — baho faqat deterministik testlar va o'qituvchi tomonidan qo'yiladi;
- **tayyor yechim yozmaydi** — tizim ko'rsatmasida bu taqiqlangan;
- **yashirin testlarni ko'rmaydi** — ularning kirishi, kutilgan/olingan chiqishi va stderr matni promptga qo'shilmaydi,
  faqat holati (masalan, `WrongAnswer`). Aks holda talaba stderr'ga kirishni chiqarib, AI orqali yashirin testni bilib olishi mumkin edi;
- boshqa talabalar, baholar, tizim sozlamalari va maxfiy kalitlarni ko'rmaydi.

Promptga faqat quyidagilar kiradi: topshiriq nomi va sharti, talabaning kodi (12 000 belgigacha), ochiq testlar natijalari
(kirish, kutilgan, olingan chiqish, xato matni), kompilyator xabari va javob tili (uz/ru/en). Bu qoidalar
`AiPromptBuilder` va `AiFeedbackProcessor.BuildContext` da jamlangan va testlar bilan tekshiriladi.

## Arxitektura

```
Talaba ──POST /submissions/{id}/ai-feedback──► AiFeedbackService ──► ai_feedback (status = Pending)
                                                                          │
                     AiFeedbackWorker (BackgroundService, SKIP LOCKED) ◄──┘
                                │
                      AiFeedbackProcessor ──► AiPromptBuilder ──► IAiAssistant ──► provayder
                                │
                    ai_feedback (Ready/Failed) + notifications (FeedbackReady)
```

- `IAiAssistant` (Application) — provayderdan mustaqil interfeys.
- `OpenAiCompatibleAssistant` (Infrastructure) — OpenAI chat completions formatidagi adapter. Bitta adapter bilan
  OpenAI, Google Gemini (OpenAI-compatible endpoint) va Ollama / LM Studio / vLLM kabi mahalliy modellar ishlaydi.
- `DisabledAiAssistant` — AI sozlanmaganda: panel ko'rinmaydi, so'rov **503** qaytaradi.
- Navbat PostgreSQL'dagi `ai_feedback` jadvalida: server qayta ishga tushsa ham so'rovlar yo'qolmaydi, bir nechta API nusxasi
  bir so'rovni ikki marta olmaydi (`FOR UPDATE SKIP LOCKED`). To'xtab qolgan so'rovlar ishga tushishda navbatga qaytariladi.
- Provayder ishlamasa so'rov 3 marta qayta uriniladi, keyin `Failed` (muvaffaqiyatsiz so'rov limitga kirmaydi).

## Sozlash

`appsettings.json` dagi `Ai` bo'limi. **API kaliti repozitoriyga yozilmaydi**:

```bash
cd backend/EduCheck.API
# OpenAI
dotnet user-secrets set "Ai:Provider" "openai"
dotnet user-secrets set "Ai:Model" "gpt-4o-mini"
dotnet user-secrets set "Ai:ApiKey" "<kalit>"

# Google Gemini
dotnet user-secrets set "Ai:Provider" "gemini"
dotnet user-secrets set "Ai:Model" "gemini-2.5-flash"
dotnet user-secrets set "Ai:ApiKey" "<kalit>"

# Mahalliy model (Ollama, kalit shart emas)
dotnet user-secrets set "Ai:Provider" "ollama"
dotnet user-secrets set "Ai:Model" "qwen2.5-coder:7b"
```

Production'da muhit o'zgaruvchilari: `Ai__Provider`, `Ai__Model`, `Ai__ApiKey`, ixtiyoriy `Ai__BaseUrl`.

| Sozlama | Standart | Izoh |
|---|---|---|
| `Ai:Provider` | `none` | `none`, `openai`, `gemini`, `ollama`, `openai-compatible` |
| `Ai:BaseUrl` | provayderga qarab | `openai-compatible` uchun majburiy |
| `Ai:MaxRequestsPerSubmission` | 3 | bitta urinish uchun |
| `Ai:DailyLimitPerUser` | 20 | 24 soat ichida, xarajatni nazorat qilish uchun |
| `Ai:MaxOutputTokens` | 800 | |
| `Ai:Temperature` | yuborilmaydi | ba'zi modellar qabul qilmaydi |
| `AiWorker:Concurrency` | 1 | parallel so'rovlar |

Endpoint qo'shimcha ravishda foydalanuvchi bo'yicha daqiqalik limit (`RateLimiting:RunPermitPerMinute`) bilan himoyalangan.

## Boshqa fon vazifalari

| Vazifa | Qayerda | Nima qiladi |
|---|---|---|
| `ExecutionWorker` | 7-hafta | urinishlarni Judge0'da tekshiradi |
| `AiFeedbackWorker` | 8-hafta | AI so'rovlarini bajaradi |
| `ReminderWorker` | 8-hafta | har 15 daqiqada: muddatga 24 soatdan kam qolgan va hali yechim yubormagan talabalarga bir martalik eslatma |
| Topshiriq e'loni | `AssignmentService.PublishAsync` | guruh talabalariga "Yangi topshiriq" bildirishnomasi (e'lon bilan bitta tranzaksiyada) |

Barcha navbatlar PostgreSQL'da bo'lgani uchun Hangfire yoki alohida broker shart emas: bu kichik va o'rta yuklama uchun
yetarli va ishonchli (tranzaksion). Redis kesh sifatida (statistika, 9-hafta) ishlatiladi.

## Bildirishnomalar

| Turi | Qachon |
|---|---|
| `AssignmentPublished` | topshiriq e'lon qilinganda |
| `SubmissionGraded` | urinish tekshirilganda |
| `FeedbackReady` | AI tushuntirishi tayyor bo'lganda |
| `DeadlineReminder` | muddatga 24 soatdan kam qolganda |
