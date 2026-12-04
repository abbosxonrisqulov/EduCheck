# Taqdimot slaydlari rejasi (12–14 slayd, 10 daqiqa nutq)

| № | Sarlavha | Mazmuni | Vizual |
|---|---|---|---|
| 1 | Titul | Mavzu, talaba, ilmiy rahbar, OTM, yil | Logotip |
| 2 | Muammo | Qo'lda tekshirish: vaqt (masalan, 30 talaba × 5 topshiriq), subyektivlik, kech fikr-mulohaza | 3 ta ikonka |
| 3 | Maqsad va vazifalar | Maqsad bir jumlada, 5–6 vazifa | Ro'yxat |
| 4 | Mavjud yechimlar tahlili | CodeRunner, LeetCode, GitHub Classroom, Judge0 bilan taqqoslash jadvali | Jadval ✓/✗ |
| 5 | Tizim imkoniyatlari | Rollar bo'yicha asosiy funksiyalar | Use-case diagramma |
| 6 | Arxitektura | Clean Architecture, komponentlar: React, API, PostgreSQL, Redis, Judge0, AI | Komponent diagramma |
| 7 | Ma'lumotlar bazasi | Asosiy jadvallar va bog'lanishlar | ER-diagramma (soddalashtirilgan) |
| 8 | Kodni xavfsiz bajarish | Navbat → fon ishchisi → Judge0 sandbox (tarmoqsiz, limitlar), qayta urinishlar | Ketma-ketlik diagrammasi |
| 9 | Baholash algoritmi | Formula, normallashtirish, misol (75 ball), eng yaxshi urinish, reyting | Formula + misol |
| 10 | AI yordamchi | Nima yuboriladi / nima yuborilmaydi, limitlar, provayderdan mustaqillik | Prompt sxemasi |
| 11 | Xavfsizlik | JWT + refresh rotation, rollar, rate limit, CSP/HSTS, audit, zaxira | Tahdid → chora jadvali |
| 12 | Interfeys | Talaba muharriri, natija, statistika sahifasi | 3 ta skrinshot |
| 13 | Sinov va natijalar | 126 avtomatik test, end-to-end sinov, o'lchangan ko'rsatkichlar (tekshirish vaqti, so'rovnoma) | Jadval / grafik |
| 14 | Xulosa va rivojlantirish | Erishilgan natijalar, cheklovlar, keyingi qadamlar (plagiat, LTI, mobil) | Ro'yxat |

Keyin: **jonli namoyish** ([himoya-ssenariy.md](himoya-ssenariy.md)).

## Dizayn bo'yicha tavsiyalar

- Bir slaydda bitta fikr, matn 6 qatordan oshmasin; tafsilotlarni nutqda ayting.
- Diagrammalar: draw.io yoki Mermaid (`docs/architecture` dagi sxemalardan foydalaning).
- Skrinshotlarni bir xil tilda (o'zbek) va bir xil brauzer o'lchamida oling.

## Kutilgan savollar va javoblar

| Savol | Qisqa javob |
|---|---|
| Talaba serverni buzib qo'ysa-chi (cheksiz sikl, fayl o'chirish, tarmoq)? | Kod API'da hech qachon bajarilmaydi. Judge0 `isolate` sandbox'i: alohida jarayon, CPU va xotira limiti, tarmoq o'chiq, fayl tizimi cheklangan |
| Talaba yashirin testlarni bilib olishi mumkinmi? | Yo'q: ular frontendga, AI'ga va hatto Judge0'ga kutilgan natija sifatida yuborilmaydi; solishtirish serverda |
| AI talabaga tayyor yechim bermaydimi? | Prompt'da taqiqlangan, javob hajmi cheklangan, limitlar bor (3 / urinish, 20 / kun). AI bahoga ta'sir qilmaydi |
| Nega Judge0, o'zingiz sandbox yozmadingizmi? | Sandbox xavfsizligi murakkab va xatoga yo'l qo'yib bo'lmaydi; Judge0 sinalgan ochiq manbali yechim, 60+ til. `ICodeExecutor` interfeysi orqali almashtirish mumkin |
| Ko'p talaba bir vaqtda yuborsa? | Urinishlar PostgreSQL navbatiga tushadi (`SKIP LOCKED`), API va Judge0 ishchilari gorizontal ko'paytiriladi, rate limit bor |
| Ko'chirmachilik (plagiat)? | Hozircha yo'q – rivojlantirish rejasida (AST o'xshashligi, MOSS) |
| Server o'chib qolsa ma'lumotlar? | Kunlik tekshirilgan zaxira, tiklash skripti sinovdan o'tgan; `Running` holatda qolgan vazifalar avtomatik navbatga qaytadi |
| Nega .NET va React? | Kuchli tiplash, yuqori unumdorlik, keng ekotizim; Clean Architecture bilan test qilish oson |
