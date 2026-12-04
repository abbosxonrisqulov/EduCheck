# Himoyadagi jonli namoyish ssenariysi (7–8 daqiqa)

## Tayyorgarlik (himoyadan bir kun oldin)

1. Server (yoki noutbuk) da stek ishga tushirilgan: `docker compose -f docker-compose.prod.yml --env-file .env.production ps`
   – hammasi `Up`, `api` `healthy`. Judge0 bitta sinov urinishini tekshirgan bo'lsin.
2. Uchta hisob tayyor va brauzerning **uchta alohida profilida** (yoki oddiy + inkognito) ochiq:
   - Administrator, O'qituvchi (`Algoritmlar` fani, `IT-21` guruhi, 5–6 talaba), Talaba (shu guruhda).
3. Oldindan tayyorlangan ma'lumotlar: 3–4 ta topshiriq, har birida 10+ urinish (statistika va reyting bo'sh bo'lmasin).
4. Namoyish uchun **yangi topshiriq** shabloni (nusxa olib qo'yish uchun matn faylda):
   - Nomi: "Ikki son yig'indisi", til: Python, ball 100, muddat: ertaga.
   - Testlar: `1 2 → 3` (ochiq), `-5 5 → 0` (yashirin), `1000000000 1000000000 → 2000000000` (yashirin).
5. Talaba kodlari matn faylda:
   - Noto'g'ri: `print(0)`
   - To'g'ri: `a, b = map(int, input().split())` / `print(a + b)`
6. AI provayderi ishlashini tekshiring. Internet bo'lmasa: mahalliy model (Ollama) yoki AI qismini skrinshot bilan ko'rsating.
7. Ekran yorug'ligi va shrift kattaligi (brauzer zoom 125%) zalda ko'rinadigan bo'lsin.

## Ssenariy

| Vaqt | Kim | Nima qilinadi | Nima deyiladi |
|---|---|---|---|
| 0:00 | – | Bosh sahifa, til tanlagich | "Platforma uch tilda ishlaydi, uchta rol bor." Tilni rus tiliga o'zgartirib, qaytaring |
| 0:30 | O'qituvchi | **Topshiriqlar → Yangi topshiriq**, shablondan to'ldirish, 3 ta test (2 tasi yashirin), **E'lon qilish** | "Yashirin testlar talabaga ham, AI'ga ham ko'rinmaydi. E'lon qilinganda talabalarga bildirishnoma boradi" |
| 2:00 | Talaba | 🔔 da yangi bildirishnoma → topshiriqni ochish. Monaco muharriri | "Talaba brauzerda kod yozadi, sintaksis ajratiladi" |
| 2:30 | Talaba | `print(0)` → **Sinab ko'rish** (faqat ochiq test) → **Yuborish** | "Kod serverda emas, izolyatsiyalangan Judge0 sandbox'ida, tarmoqsiz, vaqt va xotira limiti bilan bajariladi" |
| 3:15 | Talaba | Natija: 0 ball, testlar holati. **Tushuntirish so'rash** → AI izohi | "AI tayyor yechim bermaydi, faqat yo'naltiradi va bahoga ta'sir qilmaydi" |
| 4:15 | Talaba | To'g'ri kod → **Yuborish** → 100 ball | "Ball formulasi: maksimal ball × o'tgan testlar og'irligi ulushi" |
| 5:00 | O'qituvchi | Topshiriq urinishlari → urinishni ochish (yashirin testlar ham ko'rinadi) → baho izohi | "O'qituvchi bahoni o'zgartirishi mumkin, avtomatik ball saqlanadi, amal audit jurnaliga yoziladi" |
| 5:45 | O'qituvchi | **Statistika**: ball taqsimoti, guruh reytingi → **Excel** va **PDF** yuklab olish | "Hisobotni bir tugma bilan olish mumkin" |
| 6:30 | Administrator | Bosh sahifa statistikasi → **Audit jurnali** (hozirgi amallar ko'rinadi) | "Kim, qachon, nima qilgani yoziladi" |
| 7:00 | – | (ixtiyoriy) Terminalda `docker compose ps` yoki Uptime Kuma | "Tizim Docker'da, HTTPS avtomatik, har kuni zaxira olinadi" |

## Agar biror narsa ishlamasa

| Muammo | Zaxira harakat |
|---|---|
| Internet yo'q / AI javob bermaydi | "AI provayderi tashqi xizmat, tizim usiz ham to'liq ishlaydi" – AI izohi skrinshotini ko'rsating |
| Judge0 sekin yoki ishlamaydi | Oldindan baholangan urinishni ochib ko'rsating; Judge0 ishlamaganda urinish yo'qolmasligini (navbatga qaytishini) tushuntiring |
| Server umuman ochilmaydi | Namoyish videosi (oldindan yozib oling, 3–4 daqiqa) va slayddagi skrinshotlar |

**Maslahat:** butun namoyishni ekran yozuvchisi (OBS) bilan oldindan yozib oling. Bu ham zaxira, ham mashq.
