import { useEffect } from 'react'

/** `active` rost bo'lsa, `callback` ni har `intervalMs` da chaqiradi (masalan, urinish tekshirilayotganda). */
export function usePolling(callback: () => void, active: boolean, intervalMs = 3000) {
  useEffect(() => {
    if (!active) return
    const id = setInterval(callback, intervalMs)
    return () => clearInterval(id)
  }, [callback, active, intervalMs])
}
