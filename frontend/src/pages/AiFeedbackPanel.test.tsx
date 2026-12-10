import { render, screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { submissionsService } from '../services/studentService'
import type { AiFeedbackList } from '../types/api'
import { AiFeedbackPanel } from './AiFeedbackPanel'

const list = (overrides: Partial<AiFeedbackList>): AiFeedbackList => ({
  enabled: true,
  canRequest: true,
  cannotRequestReason: null,
  remainingToday: 5,
  items: [],
  ...overrides,
})

describe('AiFeedbackPanel', () => {
  it('AI sozlanmagan va tarix bo‘sh bo‘lsa ko‘rinmaydi', async () => {
    vi.spyOn(submissionsService, 'listAiFeedback').mockResolvedValue(list({ enabled: false, canRequest: false }))
    const { container } = render(<AiFeedbackPanel submissionId="s1" submissionStatus="Completed" />)
    await vi.waitFor(() => expect(submissionsService.listAiFeedback).toHaveBeenCalled())
    expect(container.textContent).toBe('')
  })

  it('limit tugaganda tugma o‘chiq va sababi ko‘rsatiladi', async () => {
    vi.spyOn(submissionsService, 'listAiFeedback').mockResolvedValue(
      list({ canRequest: false, cannotRequestReason: 'Bugungi limit tugadi', remainingToday: 0 }),
    )
    render(<AiFeedbackPanel submissionId="s1" submissionStatus="Completed" />)
    const button = await screen.findByRole('button', { name: 'Tushuntirish so‘rash' })
    expect((button as HTMLButtonElement).disabled).toBe(true)
    expect(screen.getByText('Bugungi limit tugadi')).toBeTruthy()
  })

  it('tayyor tushuntirish va maslahatlarni oddiy matn sifatida ko‘rsatadi', async () => {
    vi.spyOn(submissionsService, 'listAiFeedback').mockResolvedValue(
      list({
        items: [
          {
            id: 'f1',
            status: 'Ready',
            provider: 'openai',
            model: 'm',
            language: 'uz',
            explanation: '<img src=x onerror=alert(1)> sikl noto‘g‘ri',
            suggestions: ['range() chegarasini tekshiring'],
            errorMessage: null,
            createdAtUtc: '2026-12-04T10:00:00Z',
            completedAtUtc: '2026-12-04T10:00:05Z',
          },
        ],
      }),
    )
    const { container } = render(<AiFeedbackPanel submissionId="s1" submissionStatus="Completed" />)
    expect(await screen.findByText('range() chegarasini tekshiring')).toBeTruthy()
    // AI javobi HTML sifatida emas, matn sifatida chiqadi (XSS yo'q).
    expect(container.querySelector('img')).toBeNull()
    expect(screen.getByText(/onerror/)).toBeTruthy()
  })
})
