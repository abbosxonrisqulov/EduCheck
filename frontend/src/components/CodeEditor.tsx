import Editor, { loader } from '@monaco-editor/react'
import * as monaco from 'monaco-editor'
import EditorWorker from 'monaco-editor/editor/editor.worker?worker'
import TsWorker from 'monaco-editor/language/typescript/ts.worker?worker'
import { Spinner } from './ui'

// Monaco CDN'dan emas, loyiha ichidan yuklanadi: internetsiz (lokal tarmoqda) ham ishlaydi
// va tashqi skript yuklanmaydi.
self.MonacoEnvironment = {
  getWorker: (_id: string, label: string) =>
    label === 'typescript' || label === 'javascript' ? new TsWorker() : new EditorWorker(),
}
loader.config({ monaco })

interface Props {
  value: string
  language: string
  onChange?: (value: string) => void
  readOnly?: boolean
  height?: string | number
}

/** Monaco Editor (VS Code muharriri). Og'ir modul, shuning uchun sahifalarda React.lazy orqali yuklanadi. */
export default function CodeEditor({ value, language, onChange, readOnly, height = 420 }: Props) {
  return (
    <div className="code-editor">
      <Editor
        height={height}
        language={language}
        value={value}
        theme="vs-dark"
        loading={<Spinner label="Muharrir yuklanmoqda…" />}
        onChange={(v) => onChange?.(v ?? '')}
        options={{
          readOnly,
          minimap: { enabled: false },
          fontSize: 14,
          tabSize: 4,
          insertSpaces: true,
          scrollBeyondLastLine: false,
          automaticLayout: true,
          wordWrap: 'on',
        }}
      />
    </div>
  )
}
