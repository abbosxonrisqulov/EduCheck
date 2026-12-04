import { describe, expect, it } from 'vitest'
import { fmt, toneFor } from '../pages/statistics/format'
import { formatDateTime, fromLocalInput, fullName, toLocalInput } from './format'
import { isActive } from './studentAssignments'
import type { StudentAssignment } from '../types/api'

describe('format', () => {
  it('sana mahalliy vaqtda dd.MM.yyyy HH:mm', () => {
    const local = new Date(2026, 11, 4, 9, 5)
    expect(formatDateTime(local.toISOString())).toBe('04.12.2026 09:05')
    expect(formatDateTime(null)).toBe('—')
  })

  it('datetime-local qiymati UTC ga va qaytib o‘tadi', () => {
    const iso = '2026-12-04T10:30:00.000Z'
    expect(fromLocalInput(toLocalInput(iso))).toBe(iso)
  })

  it('ism va statistik formatlar', () => {
    expect(fullName({ firstName: 'Ali', lastName: 'Valiyev' })).toBe('Ali Valiyev')
    expect(fmt(null)).toBe('—')
    expect(fmt(66.6666, '%')).toBe('66.67%')
    expect(toneFor(80)).toBe('good')
    expect(toneFor(50)).toBe('warn')
    expect(toneFor(10)).toBe('bad')
  })
})

describe('isActive', () => {
  const base = { status: 'Published', dueAtUtc: '2026-12-10T00:00:00Z' } as StudentAssignment
  const now = Date.parse('2026-12-04T00:00:00Z')

  it('e’lon qilingan va muddati o‘tmagan topshiriq faol', () => {
    expect(isActive(base, now)).toBe(true)
  })

  it('muddati o‘tgan yoki yopilgan topshiriq faol emas', () => {
    expect(isActive({ ...base, dueAtUtc: '2026-12-01T00:00:00Z' }, now)).toBe(false)
    expect(isActive({ ...base, status: 'Closed' }, now)).toBe(false)
  })
})
