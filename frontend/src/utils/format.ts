const pad = (n: number) => String(n).padStart(2, '0')

/** "04.12.2026 15:30" (mahalliy vaqt). Brauzerlarda uz-UZ lokali to'liq emas, shuning uchun qo'lda formatlanadi. */
export function formatDateTime(iso: string | null | undefined): string {
  if (!iso) return '—'
  const d = new Date(iso)
  return `${pad(d.getDate())}.${pad(d.getMonth() + 1)}.${d.getFullYear()} ${pad(d.getHours())}:${pad(d.getMinutes())}`
}

/** ISO (UTC) → <input type="datetime-local"> qiymati (foydalanuvchining mahalliy vaqtida). */
export function toLocalInput(iso: string): string {
  const d = new Date(iso)
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`
}

/** <input type="datetime-local"> qiymati (mahalliy vaqt) → ISO UTC. */
export const fromLocalInput = (value: string) => new Date(value).toISOString()

export const fullName = (u: { firstName: string; lastName: string }) => `${u.firstName} ${u.lastName}`
