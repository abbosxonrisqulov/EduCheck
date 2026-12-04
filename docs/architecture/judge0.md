# Kodni xavfsiz bajarish va avtomatik baholash (7-hafta)

## Oqim

```
Talaba ──POST /submissions──► API ──► submissions + execution_jobs (Queued)
                                         │
                ExecutionWorker (BackgroundService, API ichida) ◄─┘  navbatdan oladi (FOR UPDATE SKIP LOCKED)
                       │
                       ├─► GradingService ──► ICodeExecutor ──HTTP──► Judge0 (isolate sandbox, tarmoqsiz)
                       │        har bir test uchun alohida bajarish, chiqishni EduCheck o'zi solishtiradi
                       ▼
          execution_results + grades + notifications  ──►  Submission: Completed
```

- Talaba kodi **API jarayonida hech qachon bajarilmaydi**. API faqat Judge0'ga HTTP so'rov yuboradi.
- Judge0 kodni `isolate` sandbox'ida CPU vaqti, devor vaqti, xotira va jarayonlar soni limiti bilan, **tarmoqsiz**
  (`enable_network=false`, `ALLOW_ENABLE_NETWORK=false`) bajaradi.
- **Kutilgan natija Judge0'ga yuborilmaydi**: solishtirish EduCheck'da deterministik qilinadi. Yashirin testlar faqat
  `stdin` sifatida sandbox'ga boradi.

## Baholash qoidalari

| Qoida | Tafsilot |
|---|---|
| Solishtirish | Qator oxiridagi bo'sh joylar, oxirgi bo'sh qatorlar va `\r\n` e'tiborga olinmaydi. Qator ichidagi bo'sh joylar va harf katta-kichikligi muhim (`OutputComparer`) |
| Ball | `maxScore × (o'tgan testlar og'irligi / jami og'irlik)`, 2 xonagacha (`ScoreCalculator`) |
| Kompilyatsiya xatosi | Birinchi testda aniqlanadi, qolgan testlar sandbox'ga yuborilmaydi, hammasi `CompilationError` |
| Holatlar | `Passed`, `WrongAnswer`, `TimeLimitExceeded`, `MemoryLimitExceeded`, `RuntimeError`, `CompilationError` |
| Determinizm | Bir xil kod va testlar har doim bir xil ball. AI bahoga ta'sir qilmaydi |
| O'qituvchi bahosi | `PUT /api/v1/submissions/{id}/grade` — qo'lda ball va izoh; avtomatik ball saqlanib qoladi |
| Qayta tekshirish | `POST /api/v1/submissions/{id}/regrade` — yangi vazifa, eski natijalar tarixda qoladi |

## Ishonchlilik

- Judge0 ishlamasa (ulanish yo'q, 5xx, ichki xato) vazifa navbatga qaytariladi, barcha ishlovchilar
  `Execution:RetryDelaySeconds` (20 s) kutadi. **3** muvaffaqiyatsiz urinishdan keyin urinish `Failed` bo'ladi va
  o'qituvchi uni "Qayta tekshirish" bilan qayta navbatga qo'yadi.
- Server qayta ishga tushsa, 10 daqiqadan beri `Running` holatida qolgan vazifalar avtomatik navbatga qaytariladi.
- Vazifani olish `UPDATE … WHERE id = (SELECT … FOR UPDATE SKIP LOCKED)` bilan atomik: API'ning bir nechta nusxasi
  bitta urinishni ikki marta tekshirmaydi.

## Namunaviy testlarda sinash

`POST /api/v1/student/assignments/{id}/run` — `{ "sourceCode": "...", "customInput": null }`.
Faqat **ochiq** testlar (yoki talabaning o'z kirishi) bilan bajariladi, urinish sifatida saqlanmaydi.
Foydalanuvchi bo'yicha daqiqasiga 10 ta (`RateLimiting:RunPermitPerMinute`). Judge0 ishlamasa **503**.

## Judge0'ni lokal ishga tushirish

```powershell
copy infrastructure\judge0\judge0.conf.example infrastructure\judge0\judge0.conf   # parollar va AUTHN_TOKEN ni o'zgartiring
docker compose -f infrastructure/judge0/docker-compose.yml up -d
curl http://localhost:2358/languages
```

Backend sozlamasi (bir martalik):

```powershell
cd backend\EduCheck.API
dotnet user-secrets set "Judge0:BaseUrl" "http://localhost:2358"
dotnet user-secrets set "Judge0:AuthToken" "<judge0.conf dagi AUTHN_TOKEN>"
```

`Judge0:BaseUrl` bo'sh bo'lsa, ishlovchi ishga tushmaydi: urinishlar `Navbatda` holatida qoladi (logda ogohlantirish).

### cgroup v2 muammosi

Judge0 1.13 `isolate` uchun cgroup v1 talab qiladi. Belgisi: barcha urinishlar `Internal Error` yoki
`No such file or directory @ rb_sysopen - /box/script.py`.

- **Windows (Docker Desktop, WSL2):** `%UserProfile%\.wslconfig` fayliga yozing va `wsl --shutdown` qiling:
  ```ini
  [wsl2]
  kernelCommandLine = cgroup_no_v1=none systemd.unified_cgroup_hierarchy=0
  ```
- **Linux server:** `/etc/default/grub` dagi `GRUB_CMDLINE_LINUX` ga `systemd.unified_cgroup_hierarchy=0` qo'shing,
  `sudo update-grub` va qayta yuklang.

### Til identifikatorlari

`Judge0:LanguageIds` (standart: Judge0 CE 1.13.1): Python 71, C# 51, C++ 54, Java 62 (sinf nomi `Main`),
JavaScript 63, Pascal 67. Boshqa Judge0 versiyasida `GET /languages` bilan tekshirib, appsettings'da o'zgartiring.

### Xavfsizlik

- Judge0 porti faqat `127.0.0.1` da ochiladi; API kaliti (`AUTHN_TOKEN`) majburiy.
- Judge0 konteynerlari `privileged` (isolate uchun zarur), shuning uchun ularni alohida serverda yoki VM'da
  ishlatish tavsiya etiladi.
