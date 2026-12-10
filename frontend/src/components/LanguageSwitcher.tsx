import { useTranslation } from 'react-i18next'
import { languages, type LanguageCode } from '../i18n'
import { useAuth } from '../hooks/useAuth'

/** Interfeys tili: kirgan foydalanuvchida profilga saqlanadi, aks holda brauzerda. */
export function LanguageSwitcher() {
  const { t, i18n } = useTranslation()
  const { setLanguage } = useAuth()
  return (
    <select
      className="lang-switch"
      value={i18n.language}
      onChange={(e) => void setLanguage(e.target.value as LanguageCode)}
      aria-label={t('common.language')}
    >
      {languages.map((l) => (
        <option key={l.code} value={l.code}>
          {l.label}
        </option>
      ))}
    </select>
  )
}
