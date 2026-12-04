import { lazy, Suspense, type ComponentProps } from 'react'
import { Spinner } from './ui'

const CodeEditor = lazy(() => import('./CodeEditor'))

/** Monaco faqat kerak bo'lganda yuklanadi (asosiy JS fayl yengil qoladi). */
export function LazyCodeEditor(props: ComponentProps<typeof CodeEditor>) {
  return (
    <Suspense fallback={<Spinner label="Muharrir yuklanmoqda…" />}>
      <CodeEditor {...props} />
    </Suspense>
  )
}
