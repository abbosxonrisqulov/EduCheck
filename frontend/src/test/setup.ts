import { cleanup } from '@testing-library/react'
import { afterEach, beforeEach } from 'vitest'
import i18n from '../i18n'

// Har bir test o'zbekcha (standart til) va toza DOM bilan boshlanadi.
beforeEach(async () => {
  localStorage.clear()
  await i18n.changeLanguage('uz')
})

afterEach(() => cleanup())
