// Oddiy forma validatsiyasi. Qoidalar backend'dagi DataAnnotations bilan bir xil,
// shuning uchun xato foydalanuvchiga serverga yubormasdan oldin ko'rsatiladi.

export type Errors<T> = Partial<Record<keyof T, string>>
export type Rule = (value: string) => string | null

export const required: Rule = (v) => (v.trim() ? null : 'Majburiy maydon')
export const maxLength =
  (n: number): Rule =>
  (v) =>
    v.length > n ? `Ko‘pi bilan ${n} belgi` : null
export const email: Rule = (v) => (/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(v.trim()) ? null : 'Email noto‘g‘ri')
export const password: Rule = (v) =>
  /^(?=.*\p{L})(?=.*\d).{8,128}$/u.test(v) ? null : 'Kamida 8 belgi, harf va raqam bo‘lishi kerak'
export const pattern =
  (re: RegExp, message: string): Rule =>
  (v) =>
    re.test(v) ? null : message
export const numberRange =
  (min: number, max: number): Rule =>
  (v) => {
    const n = Number(v)
    return v.trim() !== '' && Number.isFinite(n) && n >= min && n <= max ? null : `${min} dan ${max} gacha son`
  }

/** Har bir maydon uchun birinchi buzilgan qoida xabarini qaytaradi. */
export function validate<T extends object>(
  values: T,
  rules: Partial<Record<keyof T, Rule[]>>,
): Errors<T> {
  const errors: Errors<T> = {}
  for (const key of Object.keys(rules) as (keyof T)[]) {
    for (const rule of rules[key] ?? []) {
      const message = rule(String((values[key] as unknown) ?? ''))
      if (message) {
        errors[key] = message
        break
      }
    }
  }
  return errors
}

export const hasErrors = (errors: object) => Object.keys(errors).length > 0
