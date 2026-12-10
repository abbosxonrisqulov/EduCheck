import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router'
import { describe, expect, it, vi } from 'vitest'
import { AuthContext, type AuthState } from '../../store/authContext'
import type { User } from '../../types/api'
import { LoginPage } from './LoginPage'

function renderLogin(login: AuthState['login']) {
  const value: AuthState = { user: null, initializing: false, login, logout: vi.fn(), setLanguage: vi.fn() }
  return render(
    <AuthContext value={value}>
      <MemoryRouter initialEntries={['/login']}>
        <Routes>
          <Route path="/login" element={<LoginPage />} />
          <Route path="/" element={<p>Bosh sahifa ochildi</p>} />
        </Routes>
      </MemoryRouter>
    </AuthContext>,
  )
}

describe('LoginPage', () => {
  it('bo‘sh formani serverga yubormaydi va xatolarni ko‘rsatadi', async () => {
    const login = vi.fn()
    renderLogin(login)
    fireEvent.click(screen.getByRole('button', { name: 'Kirish' }))
    expect(await screen.findAllByText('Majburiy maydon')).toHaveLength(2)
    expect(login).not.toHaveBeenCalled()
  })

  it('to‘g‘ri ma’lumot bilan kiradi va bosh sahifaga o‘tadi', async () => {
    const login = vi.fn().mockResolvedValue({ role: 'Student' } as User)
    renderLogin(login)
    fireEvent.change(screen.getByLabelText('Email'), { target: { value: 'talaba@uni.uz' } })
    fireEvent.change(screen.getByLabelText('Parol'), { target: { value: 'Password123' } })
    fireEvent.click(screen.getByRole('button', { name: 'Kirish' }))
    await waitFor(() => expect(login).toHaveBeenCalledWith('talaba@uni.uz', 'Password123'))
    expect(await screen.findByText('Bosh sahifa ochildi')).toBeTruthy()
  })

  it('server xatosini ko‘rsatadi', async () => {
    const login = vi.fn().mockRejectedValue(new Error('Email yoki parol noto‘g‘ri.'))
    renderLogin(login)
    fireEvent.change(screen.getByLabelText('Email'), { target: { value: 'talaba@uni.uz' } })
    fireEvent.change(screen.getByLabelText('Parol'), { target: { value: 'wrong' } })
    fireEvent.click(screen.getByRole('button', { name: 'Kirish' }))
    expect((await screen.findByRole('alert')).textContent).toContain('noto‘g‘ri')
  })
})
