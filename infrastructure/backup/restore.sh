#!/bin/sh
# Zaxiradan tiklash. DIQQAT: maqsad bazadagi mavjud obyektlar o'chirilib, zaxiradagisi bilan almashtiriladi.
# Foydalanish: ./restore.sh /backups/educheck_20261204T020000Z.dump
# Muhit o'zgaruvchilari: PGHOST, PGPORT, PGUSER, PGPASSWORD, PGDATABASE.
set -eu

FILE="${1:?Zaxira fayli ko'rsatilmagan}"
DB="${PGDATABASE:?PGDATABASE berilmagan}"

[ -f "$FILE" ] || { echo "Fayl topilmadi: $FILE" >&2; exit 1; }
pg_restore --list "$FILE" > /dev/null

if [ "${CONFIRM_RESTORE:-}" != "yes" ]; then
  echo "'$DB' bazasi '$FILE' bilan almashtiriladi. Davom etish uchun CONFIRM_RESTORE=yes bering." >&2
  exit 2
fi

echo "[$(date -u +%FT%TZ)] Tiklash: $FILE -> $DB"
pg_restore --clean --if-exists --no-owner --no-privileges --single-transaction --dbname="$DB" "$FILE"
echo "[$(date -u +%FT%TZ)] Tayyor. API'ni qayta ishga tushiring."
