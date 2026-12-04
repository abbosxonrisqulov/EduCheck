import type { AssignmentDifficulty, AssignmentStatus, ProgrammingLanguage, SubmissionStatus, TestResultStatus, UserRole } from './api'

// Interfeys matnlari hozircha o'zbekcha; 9-haftada i18next'ga o'tkaziladi.

export const roleLabels: Record<UserRole, string> = {
  Admin: 'Administrator',
  Teacher: "O'qituvchi",
  Student: 'Talaba',
}

export const languageLabels: Record<ProgrammingLanguage, string> = {
  Python: 'Python',
  CSharp: 'C#',
  Cpp: 'C++',
  Java: 'Java',
  JavaScript: 'JavaScript',
  Pascal: 'Pascal',
}

export const difficultyLabels: Record<AssignmentDifficulty, string> = {
  Easy: 'Oson',
  Medium: "O'rta",
  Hard: 'Qiyin',
}

export const statusLabels: Record<AssignmentStatus, string> = {
  Draft: 'Qoralama',
  Published: "E'lon qilingan",
  Closed: 'Yopilgan',
}

export const statusTone = { Draft: 'neutral', Published: 'green', Closed: 'amber' } as const satisfies Record<
  AssignmentStatus,
  string
>

export const submissionStatusLabels: Record<SubmissionStatus, string> = {
  Pending: 'Navbatda',
  Running: 'Tekshirilmoqda',
  Completed: 'Tekshirildi',
  Failed: 'Xato',
}

export const submissionStatusTone = {
  Pending: 'neutral',
  Running: 'blue',
  Completed: 'green',
  Failed: 'red',
} as const satisfies Record<SubmissionStatus, string>

export const testResultLabels: Record<TestResultStatus, string> = {
  Passed: 'O‘tdi',
  WrongAnswer: 'Noto‘g‘ri javob',
  TimeLimitExceeded: 'Vaqt limiti oshdi',
  MemoryLimitExceeded: 'Xotira limiti oshdi',
  RuntimeError: 'Bajarilishda xato',
  CompilationError: 'Kompilyatsiya xatosi',
  InternalError: 'Tizim xatosi',
}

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
