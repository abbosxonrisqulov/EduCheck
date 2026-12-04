// Backend DTO'lariga mos turlar (backend/EduCheck.Application/DTOs).

export type UserRole = 'Admin' | 'Teacher' | 'Student'

export interface User {
  id: string
  email: string
  firstName: string
  lastName: string
  role: UserRole
  isActive: boolean
  createdAtUtc: string
  lastLoginAtUtc: string | null
}

export interface UserSummary {
  id: string
  email: string
  firstName: string
  lastName: string
}

export interface AuthResponse {
  accessToken: string
  accessTokenExpiresAtUtc: string
  refreshToken: string
  refreshTokenExpiresAtUtc: string
  tokenType: string
  user: User
}

export interface PagedResult<T> {
  items: T[]
  total: number
  page: number
  pageSize: number
}

export interface Subject {
  id: string
  name: string
  code: string
  description: string | null
  teacherId: string
  teacherName: string
  assignmentCount: number
  createdAtUtc: string
}

export interface SaveSubject {
  name: string
  code: string
  description: string | null
  teacherId: string | null
}

export interface Group {
  id: string
  name: string
  description: string | null
  academicYear: number | null
  curatorId: string | null
  curatorName: string | null
  memberCount: number
  createdAtUtc: string
}

export interface GroupMember {
  userId: string
  email: string
  firstName: string
  lastName: string
  joinedAtUtc: string
}

export interface GroupDetails {
  group: Group
  members: GroupMember[]
}

export interface SaveGroup {
  name: string
  description: string | null
  academicYear: number | null
  curatorId: string | null
}

export type ProgrammingLanguage = 'Python' | 'CSharp' | 'Cpp' | 'Java' | 'JavaScript' | 'Pascal'
export type AssignmentDifficulty = 'Easy' | 'Medium' | 'Hard'
export type AssignmentStatus = 'Draft' | 'Published' | 'Closed'

export interface AssignmentGroup {
  groupId: string
  groupName: string
  dueAtUtcOverride: string | null
}

export interface Assignment {
  id: string
  subjectId: string
  subjectName: string
  title: string
  description: string
  language: ProgrammingLanguage
  difficulty: AssignmentDifficulty
  status: AssignmentStatus
  publishedAtUtc: string | null
  dueAtUtc: string
  maxScore: number
  maxAttempts: number
  timeLimitMs: number
  memoryLimitKb: number
  testCaseCount: number
  hiddenTestCaseCount: number
  groups: AssignmentGroup[]
  createdAtUtc: string
  updatedAtUtc: string | null
}

export interface SaveAssignment {
  subjectId: string
  title: string
  description: string
  language: ProgrammingLanguage
  difficulty: AssignmentDifficulty
  dueAtUtc: string
  maxScore: number
  maxAttempts: number
  timeLimitMs: number
  memoryLimitKb: number
  groupIds: string[]
}

export interface TestCase {
  id: string
  input: string
  expectedOutput: string
  isHidden: boolean
  weight: number
  orderIndex: number
}

export interface SaveTestCase {
  input: string
  expectedOutput: string
  isHidden: boolean
  weight: number
  orderIndex: number | null
}
