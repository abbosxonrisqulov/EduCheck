import { describe, expect, it } from 'vitest'
import { difficultyLabels, submissionStatusLabels, testResultLabels } from '../types/labels'
import i18n, { applyLanguage } from '.'
import { en } from './locales/en'
import { ru } from './locales/ru'
import { uz } from './locales/uz'

const keys = (obj: object, prefix = ''): string[] =>
  Object.entries(obj).flatMap(([k, v]) => (typeof v === 'object' ? keys(v as object, `${prefix}${k}.`) : [`${prefix}${k}`]))

describe('tarjimalar', () => {
  it('ru va en o‘zbekcha bilan bir xil kalitlarga ega va bo‘sh qiymat yo‘q', () => {
    const base = keys(uz).sort()
    expect(keys(ru).sort()).toEqual(base)
    expect(keys(en).sort()).toEqual(base)
    for (const locale of [uz, ru, en]) {
      expect(keys(locale).filter((k) => !i18n.getFixedT(null, null)(k))).toEqual([])
    }
  })

  it('interpolatsiya o‘zgaruvchilari hamma tillarda bir xil', () => {
    const vars = (s: string) => (s.match(/{{\w+}}/g) ?? []).sort().join(',')
    const get = (obj: object, path: string) => path.split('.').reduce<unknown>((o, k) => (o as Record<string, unknown>)[k], obj) as string
    for (const key of keys(uz)) {
      expect(vars(get(ru, key)), `ru: ${key}`).toBe(vars(get(uz, key)))
      expect(vars(get(en, key)), `en: ${key}`).toBe(vars(get(uz, key)))
    }
  })

  it('enum yorliqlari joriy tilda va Object.keys ishlaydi', async () => {
    expect(submissionStatusLabels.Completed).toBe('Tekshirildi')
    expect(Object.keys(difficultyLabels)).toEqual(['Easy', 'Medium', 'Hard'])
    await i18n.changeLanguage('en')
    expect(testResultLabels.WrongAnswer).toBe('Wrong answer')
  })

  it('applyLanguage tilni saqlaydi va html lang ni o‘zgartiradi', () => {
    applyLanguage('ru')
    expect(i18n.language).toBe('ru')
    expect(localStorage.getItem('educheck.lang')).toBe('ru')
    expect(document.documentElement.lang).toBe('ru')
  })
})
