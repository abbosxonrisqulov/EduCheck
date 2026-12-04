import { describe, expect, it } from 'vitest'
import i18n from '../i18n'
import { email, hasErrors, maxLength, numberRange, password, required, validate } from './validation'

describe('validation', () => {
  it('required va email qoidalari', () => {
    expect(required('  ')).toBe('Majburiy maydon')
    expect(required('a')).toBeNull()
    expect(email('user@uni.uz')).toBeNull()
    expect(email('user@uni')).toBe('Email noto‘g‘ri')
  })

  it('parol backenddagi qoida bilan bir xil: kamida 8 belgi, harf va raqam', () => {
    expect(password('Password1')).toBeNull()
    expect(password('Parol123')).toBeNull()
    expect(password('12345678')).not.toBeNull()
    expect(password('abcdefgh')).not.toBeNull()
    expect(password('Ab1')).not.toBeNull()
  })

  it('uzunlik va son oralig‘i', () => {
    expect(maxLength(3)('abcd')).toBe('Ko‘pi bilan 3 belgi')
    expect(numberRange(1, 10)('11')).toBe('1 dan 10 gacha son')
    expect(numberRange(1, 10)('')).not.toBeNull()
    expect(numberRange(1, 10)('5')).toBeNull()
  })

  it('validate har maydon uchun birinchi xatoni qaytaradi', () => {
    const errors = validate({ email: '', name: 'ok' }, { email: [required, email], name: [required] })
    expect(errors).toEqual({ email: 'Majburiy maydon' })
    expect(hasErrors(errors)).toBe(true)
    expect(hasErrors({})).toBe(false)
  })

  it('xabarlar joriy tilda', async () => {
    await i18n.changeLanguage('ru')
    expect(required('')).toBe('Обязательное поле')
    await i18n.changeLanguage('en')
    expect(maxLength(5)('123456')).toBe('At most 5 characters')
  })
})
