import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'
import { en } from './locales/en'
import { ru } from './locales/ru'
import { uz } from './locales/uz'

export const languages = [
  { code: 'uz', label: 'O‘zbekcha' },
  { code: 'ru', label: 'Русский' },
  { code: 'en', label: 'English' },
] as const

export type LanguageCode = (typeof languages)[number]['code']

const STORAGE_KEY = 'educheck.lang'

export const isLanguage = (value: unknown): value is LanguageCode => languages.some((l) => l.code === value)

/** Kirishdan oldin brauzerda saqlangan til; kirgandan keyin foydalanuvchi profilidagi til ustun. */
function initialLanguage(): LanguageCode {
  const saved = localStorage.getItem(STORAGE_KEY)
  return isLanguage(saved) ? saved : 'uz'
}

void i18n.use(initReactI18next).init({
  resources: { uz: { translation: uz }, ru: { translation: ru }, en: { translation: en } },
  lng: initialLanguage(),
  fallbackLng: 'uz',
  interpolation: { escapeValue: false }, // React o'zi xavfsiz chiqaradi
  returnNull: false,
})

export function applyLanguage(code: LanguageCode) {
  localStorage.setItem(STORAGE_KEY, code)
  document.documentElement.lang = code
  if (i18n.language !== code) void i18n.changeLanguage(code)
}

document.documentElement.lang = i18n.language

export default i18n
