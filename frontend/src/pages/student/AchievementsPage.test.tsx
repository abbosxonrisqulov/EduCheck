import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router'
import { beforeAll, describe, expect, it, vi } from 'vitest'
import i18n from '../../i18n'
import { gamificationService } from '../../services/featuresService'
import type { Gamification } from '../../types/api'
import { AchievementsPage } from './AchievementsPage'

const data: Gamification = {
  xp: 150,
  level: 2,
  levelStartXp: 100,
  nextLevelXp: 300,
  completedAssignments: 1,
  totalAssignments: 3,
  fullScores: 1,
  currentStreakDays: 2,
  badges: [
    { code: 'first_steps', earned: true, progress: 1, target: 1, earnedAtUtc: '2026-12-01T10:00:00Z' },
    { code: 'first_try', earned: false, progress: 1, target: 3, earnedAtUtc: null },
  ],
  recent: [
    {
      assignmentId: 'a1',
      title: 'Yig‘indi',
      subjectName: 'Dasturlash',
      score: 100,
      maxScore: 100,
      percent: 100,
      xp: 150,
      completedAtUtc: '2026-12-01T10:00:00Z',
    },
  ],
}

describe('AchievementsPage', () => {
  beforeAll(async () => {
    await i18n.changeLanguage('uz')
  })

  it('daraja, nishonlar va oxirgi topshiriqlarni ko‘rsatadi', async () => {
    vi.spyOn(gamificationService, 'me').mockResolvedValue(data)
    render(
      <MemoryRouter>
        <AchievementsPage />
      </MemoryRouter>,
    )
    expect(await screen.findByText('2-daraja · Izlanuvchi')).toBeTruthy()
    expect(screen.getByText('Keyingi darajagacha 150 XP', { exact: false })).toBeTruthy()
    expect(screen.getByText('Birinchi qadam')).toBeTruthy()
    expect(screen.getByText('3 ta topshiriqni birinchi urinishda to‘liq yeching')).toBeTruthy()
    expect(screen.getAllByText('1 / 3').length).toBe(2) // bajarilgan topshiriqlar va nishon progressi
    expect(screen.getByText('Yig‘indi')).toBeTruthy()
  })
})
