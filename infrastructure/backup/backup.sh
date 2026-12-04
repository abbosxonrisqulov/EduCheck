#!/bin/sh
# PostgreSQL zaxira nusxasi: pg_dump (custom format, siqilgan) + eski nusxalarni o'chirish.
# Muhit o'zgaruvchilari: PGHOST, PGPORT, PGUSER, PGPASSWORD, PGDATABASE (libpq standarti),
# BACKUP_DIR (standart /backups), BACKUP_RETENTION_DAYS (standart 14).
# Docker Compose'dagi "db-backup" servisi buni har kuni ishga tushiradi (11-hafta).
set -eu

BACKUP_DIR="${BACKUP_DIR:-/backups}"
RETENTION_DAYS="${BACKUP_RETENTION_DAYS:-14}"
DB="${PGDATABASE:?PGDATABASE berilmagan}"
STAMP="$(date -u +%Y%m%dT%H%M%SZ)"
FILE="$BACKUP_DIR/${DB}_${STAMP}.dump"

mkdir -p "$BACKUP_DIR"
umask 077 # zaxira faqat egasiga o'qiladi (shaxsiy ma'lumotlar bor)

echo "[$(date -u +%FT%TZ)] Zaxira boshlandi: $FILE"
pg_dump --format=custom --compress=9 --no-owner --no-privileges --file="$FILE.partial" "$DB"
mv "$FILE.partial" "$FILE"

# Nusxa o'qiladiganini tekshirish (buzilgan arxiv yaroqsiz zaxiradan yomonroq).
pg_restore --list "$FILE" > /dev/null
echo "[$(date -u +%FT%TZ)] Tayyor: $(du -h "$FILE" | cut -f1)"

find "$BACKUP_DIR" -name "${DB}_*.dump" -type f -mtime "+$RETENTION_DAYS" -print -delete
