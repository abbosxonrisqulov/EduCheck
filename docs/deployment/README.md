# Serverga joylashtirish (11-hafta)

EduCheck bitta Linux serverda Docker Compose bilan ishlaydi. Tashqariga faqat **Caddy** (80/443) ochiladi:
u HTTPS sertifikatini Let's Encrypt'dan avtomatik oladi va yangilaydi, frontendni beradi va `/api/*` ni backendga uzatadi.

```
Internet ──443/80──► web (Caddy: HTTPS, statik React, xavfsizlik sarlavhalari)
                       │ /api/*
                       ▼
                     api (.NET 10, port 8080, ichki tarmoq) ──► postgres, redis
                       │ HTTP
                       ▼
                     judge0-server + judge0-workers (isolate sandbox, tarmoqsiz)

db-backup  ── har kuni pg_dump ──► ./backups
uptime-kuma (ixtiyoriy, profile: monitoring) ── 127.0.0.1:3001
```

| Fayl | Vazifasi |
|---|---|
| `docker-compose.prod.yml` | Production stek (Judge0 `include` orqali qo'shiladi) |
| `.env.production.example` | Sozlamalar namunasi. Nusxasi `.env.production` repozitoriyga qo'shilmaydi |
| `backend/Dockerfile` | API obrazi: `sdk:10.0` da yig'iladi, `aspnet:10.0` da root'siz (`$APP_UID`) ishlaydi, HEALTHCHECK bor |
| `frontend/Dockerfile` | Frontend obrazi: Node 22 da `npm ci && npm run build`, natija `caddy:2-alpine` ga |
| `infrastructure/caddy/Caddyfile` | HTTPS, CSP, HSTS, SPA marshrutlari, `/api` proksi, JSON loglar |
| `infrastructure/backup/backup.sh`, `restore.sh` | Zaxira va tiklash |

## 1. Server talablari

| Resurs | Minimal | Tavsiya (100+ talaba) |
|---|---|---|
| CPU | 2 vCPU | 4 vCPU (Judge0 ishchilari CPU'ni ko'p ishlatadi) |
| RAM | 4 GB | 8 GB |
| Disk | 30 GB SSD | 60 GB SSD (zaxiralar uchun joy qoldiring) |
| OT | Ubuntu 22.04 / 24.04, Debian 12 | |
| Dasturlar | Docker Engine 24+ va Docker Compose v2.20+ (`include` uchun) | |

**cgroup v1 (Judge0 uchun majburiy).** Judge0 1.13 dagi `isolate` cgroup v1 talab qiladi. Ubuntu 22.04+ standart holatda
cgroup v2 ishlatadi, shuning uchun bir martalik sozlash kerak:

```bash
sudo sed -i 's/^GRUB_CMDLINE_LINUX="/GRUB_CMDLINE_LINUX="systemd.unified_cgroup_hierarchy=0 /' /etc/default/grub
sudo update-grub && sudo reboot
# Tekshirish: "tmpfs" chiqishi kerak (cgroup2fs emas)
stat -fc %T /sys/fs/cgroup/
```

Tafsilotlar va boshqa yechimlar: [docs/architecture/judge0.md](../architecture/judge0.md#cgroup-v2-muammosi).
Judge0 konteynerlari `privileged`, shuning uchun serverda boshqa muhim xizmatlarni saqlamang.

## 2. Domen va tarmoq

1. Domen (masalan `educheck.example.uz`) uchun **A yozuvi** (va IPv6 bo'lsa AAAA) server IP manziliga qaratiladi.
2. Firewall'da faqat 22 (SSH), 80 va 443 (TCP) hamda 443/UDP (HTTP/3) ochiladi:
   ```bash
   sudo ufw allow OpenSSH && sudo ufw allow 80,443/tcp && sudo ufw allow 443/udp && sudo ufw enable
   ```
3. 80-port ochiq bo'lishi shart: Let's Encrypt domenni shu port orqali tekshiradi.

## 3. O'rnatish

```bash
git clone https://github.com/abbosxonrisqulov/educheck.git && cd educheck

cp .env.production.example .env.production && chmod 600 .env.production
nano .env.production          # DOMAIN, ACME_EMAIL, parollar, JWT_SIGNING_KEY, SEED_ADMIN_*

cp infrastructure/judge0/judge0.conf.example infrastructure/judge0/judge0.conf
nano infrastructure/judge0/judge0.conf   # POSTGRES_PASSWORD, REDIS_PASSWORD, AUTHN_TOKEN

docker compose -f docker-compose.prod.yml --env-file .env.production up -d --build
docker compose -f docker-compose.prod.yml --env-file .env.production ps
```

Maxfiy qiymatlarni yaratish: `openssl rand -base64 48` (JWT kaliti), `openssl rand -hex 24` (parollar).
`judge0.conf` dagi `AUTHN_TOKEN` ni `.env.production` dagi `JUDGE0_AUTH_TOKEN` ga ham yozing.

Birinchi ishga tushishda API migratsiyalarni qo'llaydi va `SEED_ADMIN_EMAIL` / `SEED_ADMIN_PASSWORD` bilan administrator
yaratadi. Kirib parolni tekshirgach, `.env.production` dan `SEED_ADMIN_PASSWORD` ni o'chirib, `up -d` ni qayta bajaring.

Tekshirish:

```bash
curl -I https://educheck.example.uz/                 # 200, Strict-Transport-Security sarlavhasi
curl https://educheck.example.uz/api/v1/health/ready # {"status":"Healthy", ...}
```

**Korporativ proksi orqasida yig'ish.** Agar `npm ci` yoki `dotnet restore` TLS xatosi bersa, ixtiyoriy CA sertifikatini
BuildKit secret sifatida bering (u obrazga yozilmaydi):
`docker build --secret id=ca,src=/path/ca.crt -t educheck-api backend`.

### Lokal sinov (domensiz)

`.env.production` da `SITE_ADDRESS=:80` va `HTTP_PORT=8088` qo'ying, keyin `http://localhost:8088` ni oching.
Bu rejimda HTTPS yo'q, faqat sinov uchun.

## 4. Yangilash

```bash
git pull
# Ixtiyoriy: obrazlarga versiya tegi
sed -i 's/^EDUCHECK_VERSION=.*/EDUCHECK_VERSION=1.1.0/' .env.production
docker compose -f docker-compose.prod.yml --env-file .env.production up -d --build
docker image prune -f
```

Migratsiyalar API ishga tushganda avtomatik qo'llanadi. Yangilashdan oldin qo'lda zaxira oling (pastga qarang).
Orqaga qaytish: oldingi `EDUCHECK_VERSION` ni qo'yib `up -d` (obrazlar saqlanib qolgan bo'lsa), kerak bo'lsa bazani zaxiradan tiklang.

## 5. Zaxira nusxalari va tiklash

`db-backup` servisi API sog'lom bo'lgach birinchi zaxirani oladi, keyin har `BACKUP_INTERVAL_SECONDS` (standart 86400)
soniyada takrorlaydi. Har bir nusxa `pg_dump -Fc` bilan olinadi, `pg_restore --list` bilan tekshiriladi va
`BACKUP_RETENTION_DAYS` (14) kundan eskilari o'chiriladi. Fayllar `BACKUP_PATH` (`./backups`) papkasida, huquqi `600`.

```bash
# Qo'lda zaxira (masalan, yangilashdan oldin)
docker compose -f docker-compose.prod.yml --env-file .env.production exec db-backup sh /scripts/backup.sh

# Tiklash (bazadagi ma'lumotlar zaxiradagisi bilan ALMASHTIRILADI)
docker compose -f docker-compose.prod.yml --env-file .env.production stop api
docker compose -f docker-compose.prod.yml --env-file .env.production exec -e CONFIRM_RESTORE=yes db-backup \
  sh /scripts/restore.sh /backups/educheck_20261204T020000Z.dump
docker compose -f docker-compose.prod.yml --env-file .env.production start api
```

**Muhim:** zaxiralarni boshqa joyga ham ko'chiring (masalan, `rclone` yoki `rsync` bilan boshqa server yoki bulutga,
cron orqali kuniga bir marta). Bitta serverdagi zaxira disk buzilsa yo'qoladi. Har oy tiklashni sinov bazasida tekshiring.

## 6. Monitoring

**Uptime Kuma** (ixtiyoriy) faqat serverning o'zida, `127.0.0.1:3001` da ochiladi:

```bash
docker compose -f docker-compose.prod.yml --env-file .env.production --profile monitoring up -d
ssh -L 3001:127.0.0.1:3001 user@server     # kompyuterdan: http://localhost:3001
```

Tavsiya etilgan kuzatuvlar:

| Nomi | Turi | Manzil |
|---|---|---|
| Sayt | HTTP(s) | `https://educheck.example.uz/` |
| API va baza | HTTP(s) - kalit so'z `Healthy` | `https://educheck.example.uz/api/v1/health/ready` |
| Judge0 | HTTP | `http://judge0-server:2358/about` (Kuma bir tarmoqda) |
| SSL muddati | Sayt kuzatuvidagi "Certificate Expiry" | 14 kun qolganda ogohlantirish |

Bildirishnomalar uchun Kuma'da Telegram yoki email kanalini ulang.

Docker'ning o'zi ham kuzatadi: `api` konteynerida HEALTHCHECK bor (`docker compose ps` da `healthy`), barcha servislarda
`restart: unless-stopped`.

## 7. Loglar

- Barcha konteynerlar `json-file` drayveri bilan, har biri **20 MB × 5 fayl** gacha (disk to'lib qolmaydi).
- API Production'da Serilog orqali **JSON** (`RenderedCompactJsonFormatter`) yozadi: har bir qatorda `@t`, `@l`, `@m`,
  `RequestPath`, `StatusCode`, `Elapsed`, `TraceId`. Caddy ham JSON log yozadi.
- Parol, token va talaba kodi logga yozilmaydi ([docs/security](../security/README.md)).

```bash
docker compose -f docker-compose.prod.yml --env-file .env.production logs -f --tail=100 api
docker compose -f docker-compose.prod.yml --env-file .env.production logs api | grep '"@l":"Error"'
docker compose -f docker-compose.prod.yml --env-file .env.production logs web | jq -r 'select(.status>=500)'
```

Foydalanuvchi amallari (kirish, rol o'zgarishi, baho o'zgartirish va h.k.) alohida **audit jurnalida** saqlanadi:
administrator paneli → "Audit jurnali".

## 8. Muammolar va yechimlar

| Belgi | Sabab va yechim |
|---|---|
| Brauzerda sertifikat xatosi, Caddy logida `acme` xatolari | DNS hali serverga qaramayapti yoki 80-port yopiq. `dig +short domen` va firewall'ni tekshiring |
| Barcha urinishlar `Failed` yoki `Internal Error` | Judge0 cgroup v2 da ishlayapti (1-bo'lim). `docker compose logs judge0-workers` |
| `api` doim `unhealthy` | `logs api`: odatda `POSTGRES_PASSWORD` yoki `JWT_SIGNING_KEY` noto'g'ri. Postgres volume eski parol bilan yaratilgan bo'lsa, parol o'zgarmaydi |
| Kirish ishlamaydi, 401 | Administrator yaratilmagan: `SEED_ADMIN_PASSWORD` berilmagan edi. Uni qo'yib `up -d` |
| 429 Too Many Requests | So'rov limitlari ishladi. `Retry-After` sarlavhasidagi soniyadan keyin qayta urining |
| AI tugmasi ko'rinmaydi | `AI_PROVIDER=none`. Provayder, model va kalitni bering ([ai-assistant.md](../architecture/ai-assistant.md)) |
| Disk to'lib qoldi | `docker system df`, eski obrazlar: `docker image prune -a`, zaxiralar: `BACKUP_RETENTION_DAYS` ni kamaytiring |

## Sinov natijasi (2026-12-04)

Stek lokal Docker'da (`SITE_ADDRESS=:80`) to'liq ishga tushirilib tekshirildi:
obrazlar yig'ildi (API 519 MB, web 111 MB), `api` HEALTHCHECK `healthy`, Caddy orqali login, topshiriq yaratish,
kod yuborish, avtomatik baholash, AI izohi, PDF va Excel eksport (konteyner ichida shriftlar bilan) ishladi;
Monaco muharriri CSP bilan konsol xatolarisiz ochildi; xavfsizlik sarlavhalari (CSP, HSTS, X-Frame-Options) javoblarda bor;
`db-backup` 50 KB lik tekshirilgan zaxira yaratdi (18 jadval ma'lumoti).
