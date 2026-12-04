import type { AssignmentDifficulty, AssignmentStatus, ProgrammingLanguage, UserRole } from './api'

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
