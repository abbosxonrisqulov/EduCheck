# Bitiruv malakaviy ishi (BMI) uchun materiallar

Mavzu (taklif): **"Informatika fanidan uy vazifalarini avtomatik tekshirish va sun'iy intellekt yordamida izohlash
veb-platformasini ishlab chiqish (EduCheck)"**.

Bu papkadagi materiallar BMI matnini yozish va himoyaga tayyorlanish uchun asos. Matnni o'z so'zlaringiz bilan yozing,
quyidagilar – reja va loyihadan olingan faktlar.

| Fayl | Mazmuni |
|---|---|
| [README.md](README.md) | BMI tuzilmasi, har bir bob uchun loyihadagi manbalar, raqamlar |
| [himoya-ssenariy.md](himoya-ssenariy.md) | Himoyadagi jonli namoyish ssenariysi (7–8 daqiqa) va zaxira reja |
| [slaydlar.md](slaydlar.md) | Taqdimot slaydlari rejasi (12–14 slayd) va kutilgan savollarga javoblar |

## BMI tuzilmasi

### Kirish (3–4 bet)
- **Dolzarbligi:** informatika o'qituvchisi har hafta o'nlab dasturlarni qo'lda tekshiradi; tekshirish sekin, subyektiv,
  talaba xato sababini kech biladi.
- **Maqsad:** dasturlarni xavfsiz muhitda avtomatik tekshiradigan, natijani darhol beradigan va xatoni AI yordamida
  tushuntiradigan veb-platforma yaratish.
- **Vazifalar:** mavjud tizimlar tahlili; talablar; arxitektura va ma'lumotlar bazasi; xavfsiz kod bajarish;
  baholash algoritmi; AI integratsiyasi; statistika va hisobotlar; sinov va joylashtirish.
- **Obyekt:** ta'lim muassasalarida dasturlash topshiriqlarini baholash jarayoni. **Predmet:** avtomatik baholash
  usullari va veb-texnologiyalar.
- **Amaliy ahamiyati:** o'qituvchi vaqtini tejash, obyektiv baho, talabaga tezkor fikr-mulohaza, uch tilli interfeys.

### I bob. Mavzu tahlili va talablar (12–15 bet)
1. Avtomatik baholash tizimlari tarixi va turlari (online judge, LMS plaginlari).
2. Mavjud yechimlar taqqoslamasi: Codeforces / LeetCode (musobaqa yo'nalishi), Moodle CodeRunner (LMS ichida),
   GitHub Classroom (CI asosida), Judge0 (faqat bajarish xizmati). Jadval: o'qituvchi paneli, yashirin testlar,
   o'zbek tili, AI izoh, o'z serverida o'rnatish.
3. Funksional talablar (rollar bo'yicha) va nofunksional talablar (xavfsizlik, ishonchlilik, tezlik, kengayish).
   Manba: loyiha rejasi hujjati, [docs/api](../api/README.md).
4. Use-case diagramma (Talaba, O'qituvchi, Administrator, Judge0, AI provayder).

### II bob. Tizimni loyihalash (15–20 bet)
1. **Arxitektura:** Clean Architecture (Domain, Application, Infrastructure, API), qatlamlar bog'liqligi avtomatik
   test bilan tekshiriladi. Manba: [docs/architecture](../architecture/README.md).
2. **Texnologiyalar tanlovi** va asoslash: .NET 10 / ASP.NET Core, PostgreSQL 17, Redis, React 19 + TypeScript + Vite,
   Monaco Editor, Judge0, Docker, Caddy.
3. **Ma'lumotlar bazasi:** ER-diagramma, asosiy jadvallar, indekslar. Manba: [docs/database](../database/README.md).
4. **Kod bajarish oqimi:** navbat (`FOR UPDATE SKIP LOCKED`), fon ishchisi, Judge0 sandbox, qayta urinishlar.
   Manba: [judge0.md](../architecture/judge0.md). Sxema: ketma-ketlik diagrammasi.
5. **Baholash algoritmi:** og'irlikli testlar formulasi, chiqishni normallashtirish, statistika va reyting.
   Manba: [grading.md](../architecture/grading.md).
6. **AI yordamchi:** provayderdan mustaqil interfeys, prompt tuzilishi, yashirin testlarni yashirish, limitlar.
   Manba: [ai-assistant.md](../architecture/ai-assistant.md).
7. **Xavfsizlik modeli:** tahdidlar va choralar jadvali. Manba: [docs/security](../security/README.md).

### III bob. Amalga oshirish va sinov (15–20 bet)
1. Backend: asosiy servislar, API (REST, ProblemDetails, versiyalash), autentifikatsiya (JWT + refresh rotation).
2. Frontend: sahifalar, Monaco muharriri, i18n (uz/ru/en), statistika grafiklari. Skrinshotlar.
3. Statistika va hisobotlar (Excel, PDF), bildirishnomalar, audit jurnali.
4. **Sinov:** 106 backend testi (unit + integratsion), 20 frontend testi, xavfsizlik testlari, brauzerda end-to-end
   sinov. Manba: [docs/testing](../testing/README.md).
5. **Joylashtirish:** Docker Compose, HTTPS, zaxira, monitoring. Manba: [docs/deployment](../deployment/README.md).
6. Samaradorlik baholashi (o'zingiz o'lchang, pastdagi jadval).

### Xulosa (2–3 bet)
Natijalar vazifalar bo'yicha, cheklovlar (masalan, Judge0 uchun cgroup v1; plagiat tekshiruvi yo'q) va rivojlantirish
yo'nalishlari: plagiat aniqlash (AST o'xshashligi), LMS bilan integratsiya (LTI), mobil ilova, qo'shimcha tillar,
kod sifati tahlili (linter), bir nechta Judge0 serveri.

### Foydalanilgan adabiyotlar va ilovalar
- Ilova A: ER-diagramma. Ilova B: API endpointlari jadvali. Ilova C: foydalanuvchi qo'llanmasi
  ([docs/user-guide](../user-guide/README.md)). Ilova D: asosiy kod parchalari (`ScoreCalculator`, `GradingService`,
  `AiPromptBuilder`).

## Loyiha raqamlari (2026-12-04 holatiga)

| Ko'rsatkich | Qiymat |
|---|---|
| Ishlab chiqish davri | 11 hafta |
| Backend loyihalari | 5 (Domain, Application, Infrastructure, API, Tests) |
| REST endpointlar | ~60, 12 controller |
| Ma'lumotlar bazasi | PostgreSQL, EF Core migratsiyalari |
| Dasturlash tillari (talaba uchun) | Python, C#, C++, Java, JavaScript, Pascal |
| Interfeys tillari | O'zbek, rus, ingliz |
| Avtomatik testlar | 106 backend + 20 frontend, hammasi o'tadi |
| Docker obrazlari | API 519 MB, web 111 MB |

### O'zingiz o'lchashingiz kerak bo'lgan ko'rsatkichlar

BMI'da bu raqamlar real o'lchov bilan bo'lishi kerak (taxmin yozmang):

| Ko'rsatkich | Qanday o'lchanadi |
|---|---|
| Bitta urinishni tekshirish vaqti | Bir nechta topshiriqda `submissions.created_at_utc` va `grades` vaqti farqi (o'rtacha, 95-persentil) |
| Bir vaqtda yuborishlar | 30–50 talaba bir vaqtda yuborganda navbat uzunligi va tekshirish vaqti (k6 yoki oddiy skript) |
| O'qituvchi vaqtini tejash | 1 guruh × 1 topshiriqni qo'lda tekshirish vaqti vs. platformada |
| Talabalar fikri | 10–20 talaba bilan sinov va qisqa so'rovnoma (qulaylik, AI izohining foydaliligi, 1–5 ball) |
| AI izohi sifati | 20–30 xato urinish bo'yicha o'qituvchi bahosi: to'g'ri sabab / qisman / noto'g'ri |
