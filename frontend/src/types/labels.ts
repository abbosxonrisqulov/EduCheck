import i18n from '../i18n'
import type {
  AiFeedbackStatus,
  AssignmentDifficulty,
  AssignmentStatus,
  CalendarItemKind,
  NotificationType,
  ProgrammingLanguage,
  SubmissionStatus,
  TestResultStatus,
  UserRole,
} from './api'

/**
 * Enum yorliqlari joriy tilda. Proxy har murojaatda i18n'dan o'qiydi, shuning uchun `statusLabels[s]` kabi
 * chaqiruvlar til almashganda ham to'g'ri matn qaytaradi.
 */
function translated<K extends string>(prefix: string, keys: readonly K[]): Record<K, string> {
  // Kalitlar nishon obyektda turadi, shuning uchun Object.keys() ham ishlaydi (masalan, select variantlari uchun).
  const target = Object.fromEntries(keys.map((k) => [k, k])) as unknown as Record<K, string>
  return new Proxy(target, {
    get: (obj, key) => (typeof key === 'string' && key in obj ? i18n.t(`${prefix}.${key}`) : undefined),
  })
}

export const roleLabels = translated<UserRole>('enums.role', ['Admin', 'Teacher', 'Student'])

export const languageLabels: Record<ProgrammingLanguage, string> = {
  Python: 'Python',
  CSharp: 'C#',
  Cpp: 'C++',
  Java: 'Java',
  JavaScript: 'JavaScript',
  Pascal: 'Pascal',
}

export const difficultyLabels = translated<AssignmentDifficulty>('enums.difficulty', ['Easy', 'Medium', 'Hard'])

export const statusLabels = translated<AssignmentStatus>('enums.assignmentStatus', ['Draft', 'Published', 'Closed'])

export const statusTone = { Draft: 'neutral', Published: 'green', Closed: 'amber' } as const satisfies Record<
  AssignmentStatus,
  string
>

export const submissionStatusLabels = translated<SubmissionStatus>('enums.submissionStatus', ['Pending', 'Running', 'Completed', 'Failed'])

export const submissionStatusTone = {
  Pending: 'neutral',
  Running: 'blue',
  Completed: 'green',
  Failed: 'red',
} as const satisfies Record<SubmissionStatus, string>

export const testResultLabels = translated<TestResultStatus>('enums.testResult', [
  'Passed',
  'WrongAnswer',
  'TimeLimitExceeded',
  'MemoryLimitExceeded',
  'RuntimeError',
  'CompilationError',
  'InternalError',
])

export const aiStatusLabels = translated<AiFeedbackStatus>('enums.aiStatus', ['Pending', 'Running', 'Ready', 'Failed'])
export const notificationTypeLabels = translated<NotificationType>('enums.notificationType', [
  'System',
  'AssignmentPublished',
  'DeadlineReminder',
  'SubmissionGraded',
  'FeedbackReady',
  'EventReminder',
])

export const calendarKindLabels = translated<CalendarItemKind>('enums.calendarKind', ['Deadline', 'Lesson', 'Exam', 'Reminder', 'Other'])

/** Monaco Editor til identifikatorlari. */
export const monacoLanguage: Record<ProgrammingLanguage, string> = {
  Python: 'python',
  CSharp: 'csharp',
  Cpp: 'cpp',
  Java: 'java',
  JavaScript: 'javascript',
  Pascal: 'pascal',
}

/** Bo'sh muharrir uchun boshlang'ich kod (stdin'dan o'qib, stdout'ga yozish). */
export const starterCode: Record<ProgrammingLanguage, string> = {
  Python: '# Kirish: input(), chiqish: print()\n\n',
  CSharp:
    'using System;\n\nclass Program\n{\n    static void Main()\n    {\n        var line = Console.ReadLine();\n        \n    }\n}\n',
  Cpp: '#include <bits/stdc++.h>\nusing namespace std;\n\nint main() {\n    \n    return 0;\n}\n',
  Java:
    'import java.util.*;\n\npublic class Main {\n    public static void main(String[] args) {\n        Scanner in = new Scanner(System.in);\n        \n    }\n}\n',
  JavaScript:
    "const input = require('fs').readFileSync(0, 'utf8').trim().split('\\n');\n\n",
  Pascal: 'program Solution;\nvar\n  a: integer;\nbegin\n  \nend.\n',
}
