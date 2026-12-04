// Access token faqat xotirada (XSS orqali o'g'irlash qiyinroq bo'lsin), refresh token esa
// sahifa yangilanganda sessiyani tiklash uchun localStorage'da saqlanadi.

const REFRESH_KEY = 'educheck.refreshToken'

let accessToken: string | null = null

export const tokenStore = {
  getAccessToken: () => accessToken,
  setAccessToken: (token: string | null) => {
    accessToken = token
  },
  getRefreshToken: () => localStorage.getItem(REFRESH_KEY),
  setRefreshToken: (token: string | null) => {
    if (token) localStorage.setItem(REFRESH_KEY, token)
    else localStorage.removeItem(REFRESH_KEY)
  },
  clear: () => {
    accessToken = null
    localStorage.removeItem(REFRESH_KEY)
  },
}
