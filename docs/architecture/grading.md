# Baholash algoritmi

Bu hujjat urinish qanday ball olishini va statistika qaysi ballni hisobga olishini tavsiflaydi.
Bajarish oqimi va sandbox: [judge0.md](judge0.md).

## 1. Urinish balli

Har bir topshiriqda `maxScore` (masalan 100) va testlar ro'yxati bor. Har bir testning **og'irligi** (`weight`, standart 1)
va ochiq/yashirin belgisi bor.

```
GRADE(urinish):
    natijalar = []
    har bir test uchun (tartib bo'yicha):
        agar avvalgi testda kompilyatsiya xatosi bo'lgan bo'lsa:
            natijalar += (test, CompilationError)            # sandbox'ga qayta yuborilmaydi
            davom et
        chiqish = Judge0.bajar(kod, stdin = test.input, vaqt_limiti, xotira_limiti)
        holat = 
            Passed            agar chiqish muvaffaqiyatli va NORMALIZE(stdout) == NORMALIZE(test.expected)
            WrongAnswer       agar chiqish muvaffaqiyatli, lekin natija boshqa
            TimeLimitExceeded | MemoryLimitExceeded | RuntimeError | CompilationError   (Judge0 holatiga ko'ra)
        natijalar += (test, holat)

    ball = ROUND( maxScore × Σ weight(o'tgan) / Σ weight(barchasi), 2 )
```

`NORMALIZE`: `\r\n` → `\n`, har bir qator oxiridagi bo'sh joylar va oxirgi bo'sh qatorlar olib tashlanadi.
Qator ichidagi bo'sh joylar va harflarning katta-kichikligi **muhim** (`OutputComparer`).

**Misol.** `maxScore = 100`, testlar: ochiq (1), yashirin (1), yashirin (2). Talaba birinchi va uchinchisidan o'tdi:
`100 × (1 + 2) / 4 = 75.00`.

Kod: `EduCheck.Application/Grading/ScoreCalculator.cs`, `OutputComparer.cs`, `GradingService.cs`.
Testlar: `EduCheck.Tests/Grading/GradingRulesTests.cs`.

## 2. Asosiy xususiyatlar

| Xususiyat | Qanday ta'minlanadi |
|---|---|
| **Deterministik** | Ball faqat testlar natijasiga bog'liq. Bir xil kod va testlar har doim bir xil ball beradi |
| **Yashirin testlar sir** | Kutilgan natija Judge0'ga ham yuborilmaydi, solishtirish EduCheck ichida. Talabaga yashirin testning faqat holati ko'rsatiladi, kirish/chiqish emas. AI'ga ham yuborilmaydi |
| **AI bahoga ta'sir qilmaydi** | AI faqat urinish baholangandan keyin tushuntirish beradi; ball maydonlariga yozmaydi |
| **Xavfsiz bajarish** | Kod faqat Judge0 sandbox'ida (tarmoqsiz, limitlar bilan), API jarayonida hech qachon |
| **Ishonchli** | Judge0 ishlamasa vazifa 3 martagacha qayta navbatga qo'yiladi, keyin `Failed` va o'qituvchi "Qayta tekshirish" qiladi |

## 3. Yakuniy ball

`Grade.FinalScore = OverrideScore ?? AutoScore`.

- `AutoScore` – yuqoridagi algoritm natijasi, o'zgarmaydi.
- O'qituvchi `PUT /api/v1/submissions/{id}/grade` bilan `0 ≤ ball ≤ maxScore` qo'lda ball va izoh qo'yishi mumkin.
  Bu `OverrideScore` ga yoziladi, avtomatik ball tarix uchun saqlanadi, amal audit jurnaliga tushadi.
- "Qayta tekshirish" (`regrade`) yangi bajarish vazifasini yaratadi va `AutoScore` ni yangilaydi.

## 4. Urinishlar va muddat

- Muddat (`dueAtUtc`) o'tgach yangi urinish qabul qilinmaydi.
- `maxAttempts > 0` bo'lsa, shuncha urinishdan keyin yuborish yopiladi; `0` – cheksiz.
- "Sinab ko'rish" (`/run`) faqat ochiq testlar yoki talabaning o'z kirishi bilan ishlaydi va urinish hisoblanmaydi.

## 5. Statistika va reyting

**Topshiriq bo'yicha talaba natijasi** – talabaning **eng yuqori `FinalScore`** li urinishi
(teng bo'lsa, eng keyingi urinish). Baholanmagan urinishlar baholanganlardan keyin turadi.

**Topshiriq statistikasi:** topshirgan / jami talabalar, o'rtacha, mediana, eng yuqori va eng past ball,
ball taqsimoti (0–20%, 20–40%, ..., 80–100%; 100% oxirgi guruhga tushadi), eng ko'p uchragan xato turlari.

**Guruh reytingi** (o'qituvchi faqat o'z fanlaridagi topshiriqlarni ko'radi, `subjectId` bilan filtr):

```
har bir talaba uchun:
    jami     = Σ (har bir topshiriqdagi eng yuqori ball, topshirilmagan = 0)
    bajarilgan = baholangan topshiriqlar soni
saralash: jami ↓, bajarilgan ↓, ism ↑
o'rin: "competition ranking" – jami va bajarilgan teng bo'lsa o'rin bir xil (1, 1, 3, ...)
foiz = jami / Σ maxScore × 100 (1 xona)
```

Talaba boshqa talabalarning ismi va balini ko'rmaydi, faqat o'zining natijalari va fanlar bo'yicha foizini.

Kod: `EduCheck.Application/Services/StatisticsService.cs`. API: [docs/api/statistics.md](../api/statistics.md).
