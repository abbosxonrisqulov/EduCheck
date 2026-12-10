import { useCallback, useEffect, useState } from 'react'
import { getErrorMessage } from '../services/apiClient'

export interface AsyncState<T> {
  data: T | undefined
  loading: boolean
  error: string | null
  reload: () => void
  setData: (data: T) => void
}

/** Sahifa ochilganda ma'lumot yuklash: yuklanish, xato va qayta yuklash holatlari bilan. */
export function useAsync<T>(loader: () => Promise<T>, deps: unknown[] = []): AsyncState<T> {
  const [data, setData] = useState<T>()
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [version, setVersion] = useState(0)

  // Loader har renderda yangi funksiya; u faqat deps o'zgarganda qayta ishga tushadi.
  // eslint-disable-next-line react/use-memo, react-hooks/exhaustive-deps
  const load = useCallback(loader, deps)

  useEffect(() => {
    let cancelled = false
    // Ma'lumot yuklash tashqi tizim (API) bilan sinxronlash, shuning uchun bu yerda holatni yangilash o'rinli.
    // eslint-disable-next-line react/set-state-in-effect
    setLoading(true)
    setError(null)
    load()
      .then((result) => !cancelled && setData(result))
      .catch((e: unknown) => !cancelled && setError(getErrorMessage(e)))
      .finally(() => !cancelled && setLoading(false))
    return () => {
      cancelled = true
    }
  }, [load, version])

  const reload = useCallback(() => setVersion((v) => v + 1), [])
  return { data, loading, error, reload, setData }
}
