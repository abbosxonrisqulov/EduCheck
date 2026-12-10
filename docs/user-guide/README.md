# Foydalanuvchi qo'llanmasi

EduCheck – informatika uy vazifalarini avtomatik tekshirish platformasi. Uchta rol bor:

| Rol | Nima qiladi |
|---|---|
| [Talaba](#talaba) | Topshiriqlarni ko'radi, kod yozadi, yuboradi, ball va AI izohini oladi |
| [O'qituvchi](#oqituvchi) | Fan, guruh, topshiriq va testlar yaratadi, natijalarni ko'radi, baho qo'yadi, hisobot yuklab oladi |
| [Administrator](#administrator) | Foydalanuvchilarni boshqaradi, umumiy statistika va audit jurnalini ko'radi |

**Til.** Yuqori paneldagi tanlagich bilan o'zbek, rus yoki ingliz tilini tanlang. Tanlov hisobingizda saqlanadi.
**Bildirishnomalar.** 🔔 belgisi o'qilmagan xabarlar sonini ko'rsatadi: yangi topshiriq, natija tayyor, muddat yaqinlashdi.

---

## Talaba

### Ro'yxatdan o'tish va kirish

1. Saytni oching → **"Talaba sifatida ro'yxatdan o'ting"**. Ism, familiya, email va parol (kamida 8 belgi, harf va raqam) kiriting.
2. **Kirish** sahifasida email va parol bilan kiring.
3. O'qituvchi sizni guruhga qo'shgandan keyin topshiriqlar ko'rina boshlaydi.

### Topshiriqni bajarish

1. **Topshiriqlarim** – sizga berilgan topshiriqlar, muddat va holat (yangi, yuborilgan, baholangan, muddati o'tgan).
2. Topshiriqni oching. Chapda **masala sharti**, vaqt va xotira limiti, urinishlar soni va **namunaviy testlar**;
   o'ngda kod muharriri (Python, C#, C++, Java, JavaScript, Pascal – topshiriq tiliga qarab).
3. Dastur ma'lumotni **standart kirishdan** (`input()`, `Console.ReadLine()`, `cin`...) o'qib, natijani **standart chiqishga**
   chiqarishi kerak. Ortiqcha matn ("Natija:" kabi) chiqarmang.
4. **Sinab ko'rish** – kod faqat namunaviy testlar (yoki "O'z kirishim bilan" belgilansa – siz yozgan kirish) bilan
   tekshiriladi. Bu urinish hisoblanmaydi.
5. **Yechimni yuborish** – kod barcha testlar, shu jumladan **yashirin** testlar bilan tekshiriladi. Natija bir necha
   soniyada chiqadi.

### Natijani tushunish

| Holat | Ma'nosi |
|---|---|
| ✅ Passed | Test o'tdi |
| WrongAnswer | Dastur ishladi, lekin javob noto'g'ri |
| TimeLimitExceeded | Dastur vaqt limitidan ko'p ishladi (cheksiz sikl yoki sekin algoritm) |
| MemoryLimitExceeded | Xotira limitidan oshdi |
| RuntimeError | Dastur xato bilan to'xtadi (masalan, nolga bo'lish, indeks chegaradan chiqdi) |
| CompilationError | Kod kompilyatsiya qilinmadi – xato matni ko'rsatiladi |

Ball = maksimal ball × (o'tgan testlar og'irligi / jami og'irlik). Yashirin testlarning kirish va chiqishi ko'rsatilmaydi,
faqat holati. Bir nechta urinish bo'lsa **eng yuqori ball** hisobga olinadi.

### AI yordamchi

Urinish sahifasida **"Tushuntirish so'rash"** tugmasi (agar administrator serverda AI provayderini ulagan bo'lsa). AI xatoning sababini va
nimaga e'tibor berishni tushuntiradi, lekin **tayyor yechim bermaydi va bahoga ta'sir qilmaydi**. Bitta urinish uchun
3 ta, kuniga 20 ta so'rov.

### Natijalarim

Barcha topshiriqlar bo'yicha eng yuqori ball, fanlar bo'yicha foiz va guruhdagi o'rningiz.

### Yutuqlarim

Har bir bajarilgan topshiriq uchun **XP** (tajriba ballari) olasiz: ball foizi, to'liq ball, birinchi urinishda yechish va
muddatida topshirish uchun bonuslar. XP to'plangan sari **daraja** oshadi ("Yangi boshlovchi" → "Ekspert"), maxsus
yutuqlar uchun **nishonlar** beriladi (masalan, "Birinchi urinishda", "O'z vaqtida", "Qiyin cho'qqi").

### Kalendar

**Kalendar** sahifasida topshiriq muddatlari, darslar, imtihonlar va eslatmalar bitta oy jadvalida. Yechim yuborilgan
muddatlar yashil rangda ustidan chizilgan. O'zingiz uchun shaxsiy eslatma qo'shishingiz mumkin. Hodisa boshlanishidan
24 soat oldin bildirishnoma keladi.

---

## O'qituvchi

O'qituvchi hisobini administrator yaratadi.

### 1. Fan va guruh

1. **Fanlar** → "Yangi fan": nomi va kodi (masalan, "Algoritmlar", `ALG101`).
2. **Guruhlar** → "Yangi guruh", keyin guruhni ochib **"Talaba qo'shish"** – ism yoki email bo'yicha qidiring.

### 2. Topshiriq yaratish

1. **Topshiriqlar** → "Yangi topshiriq": fan, nom, **mavzu** (masalan, "Sikllar" — analitika uchun), shart, dasturlash tili, qiyinlik, muddat,
   maksimal ball, urinishlar soni (0 – cheksiz), vaqt va xotira limiti, guruhlar.
2. **Test holatlari** qo'shing: kirish, kutilgan chiqish, og'irlik va **yashirin** belgisi.
   - Kamida bitta ochiq (namunaviy) test qo'ying – talaba formatni tushunsin.
   - Asosiy tekshiruvni yashirin testlar bilan qiling: chegaraviy holatlar, katta sonlar, bo'sh kirish.
   - Qator oxiridagi bo'sh joylar e'tiborga olinmaydi, lekin harf katta-kichikligi muhim.
3. **"E'lon qilish"** – guruh talabalariga bildirishnoma boradi. E'londan keyin ham testlarni tahrirlash mumkin;
   kerak bo'lsa urinishlarni "Qayta tekshirish" qiling.
4. **"Yopish"** – yangi urinishlar qabul qilinmaydi, **"Qayta ochish"** – qaytadan.

### 3. Natijalarni ko'rish va baholash

- Topshiriq sahifasida **urinishlar ro'yxati**. Urinishni ochsangiz kod, har bir test natijasi (yashirinlar ham) va
  AI izohlari ko'rinadi.
- **Bahoni o'zgartirish**: ball (0 – maksimal) va izoh. Avtomatik ball saqlanib qoladi, o'zgarish audit jurnaliga yoziladi.
- **Qayta tekshirish**: testlarni o'zgartirgandan keyin yoki Judge0 vaqtincha ishlamagan bo'lsa.

### 4. Statistika va hisobotlar

**Statistika** sahifasida:
- topshiriq bo'yicha: topshirganlar soni, o'rtacha, mediana, ball taqsimoti, ko'p uchragan xatolar, talabalar baholari;
- guruh reytingi (fan bo'yicha filtr bilan);
- **Excel** va **PDF** tugmalari – baholar jadvali yoki reytingni yuklab olish.

### 5. Analitika, kod o'xshashligi va kalendar

- **Analitika**: qaysi mavzularda talabalar ko'proq xato qilayotgani, topshiriqlarning belgilangan va natijalar bo'yicha
  qiyinligi, eng ko'p yiqilgan testlar va guruhlarning umumiy natijasi (guruh va fan bo'yicha filtr).
- **Kod o'xshashligi**: topshiriqni tanlang – bir-biriga o'xshash yechimlar juftligi foiz bilan ko'rsatiladi,
  "Solishtirish" ikki kodni yonma-yon, mos qatorlarni belgilab ochadi. O'zgaruvchi nomlari va izohlar hisobga olinmaydi.
  Bu **ayblov emas**, faqat tekshirish uchun signal: oddiy masalalarda yechimlar tabiiy ravishda o'xshash bo'ladi.
  Natija talabaga ko'rinmaydi va ballga ta'sir qilmaydi.
- **Kalendar**: guruh uchun dars, imtihon yoki eslatma qo'shing – guruh talabalariga ko'rinadi va 24 soat oldin
  bildirishnoma boradi. Topshiriq muddatlari avtomatik chiqadi.

---

## Administrator

- **Foydalanuvchilar**: qidirish, rol bo'yicha filtr; **o'qituvchi yaratish**; rolni o'zgartirish; bloklash/faollashtirish.
  Bloklangan foydalanuvchining so'rovlari darhol rad etiladi.
- **Bosh sahifa**: umumiy statistika – talaba, o'qituvchi, fan va guruhlar soni, e'lon qilingan topshiriqlar,
  urinishlar (jami, 7 kunlik va kunlik grafik), tekshirish navbati, AI so'rovlari, o'rtacha ball foizi.
- **Audit jurnali**: kim, qachon, qaysi amalni bajargan (kirish, muvaffaqiyatsiz kirish, foydalanuvchi yaratish,
  rol o'zgarishi, fan, guruh, topshiriq va testlardagi o'zgarishlar, urinish yuborish, baho o'zgartirish, AI so'rovi), sana, amal turi va foydalanuvchi bo'yicha filtr.
- Server, zaxira va monitoring: [docs/deployment](../deployment/README.md).

---

## Ko'p beriladigan savollar

**Kodim kompyuterimda ishlaydi, lekin WrongAnswer.** Chiqish formatini tekshiring: ortiqcha matn, bo'sh joy yoki
qo'shimcha qator; sonlarni bitta qatorda yoki alohida qatorda chiqarish shartga mos kelishi kerak. Yashirin testlarda
chegaraviy holatlar bo'lishi mumkin.

**Natija uzoq vaqt "Kutilmoqda".** Tekshirish tizimi band yoki vaqtincha ishlamayapti; urinish avtomatik qayta
tekshiriladi. Uzoq davom etsa o'qituvchiga murojaat qiling.

**"Juda ko'p so'rov" xabari.** Qisqa vaqtda juda ko'p so'rov yuborildi. Bir daqiqa kuting.

**Parolni unutdim.** Administratorga murojaat qiling.
