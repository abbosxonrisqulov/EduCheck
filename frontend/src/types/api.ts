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
  preferredLanguage: 'uz' | 'ru' | 'en'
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

export type SubmissionStatus = 'Pending' | 'Running' | 'Completed' | 'Failed'
export type TestResultStatus =
  | 'Passed'
  | 'WrongAnswer'
  | 'TimeLimitExceeded'
  | 'MemoryLimitExceeded'
  | 'RuntimeError'
  | 'CompilationError'
  | 'InternalError'

export interface StudentAssignment {
  id: string
  subjectId: string
  subjectName: string
  title: string
  language: ProgrammingLanguage
  difficulty: AssignmentDifficulty
  status: AssignmentStatus
  dueAtUtc: string
  maxScore: number
  maxAttempts: number
  attemptsUsed: number
  bestScore: number | null
  lastSubmissionStatus: SubmissionStatus | null
  lastSubmittedAtUtc: string | null
}

export interface SampleTest {
  orderIndex: number
  input: string
  expectedOutput: string
}

export interface StudentAssignmentDetails {
  assignment: StudentAssignment
  description: string
  timeLimitMs: number
  memoryLimitKb: number
  sampleTests: SampleTest[]
  hiddenTestCount: number
  canSubmit: boolean
  cannotSubmitReason: string | null
}

export interface SubmissionSummary {
  id: string
  assignmentId: string
  attemptNumber: number
  language: ProgrammingLanguage
  status: SubmissionStatus
  submittedAtUtc: string
  isLate: boolean
  score: number | null
  maxScore: number | null
  passedTests: number | null
  totalTests: number | null
}

export interface TeacherSubmission {
  id: string
  studentId: string
  studentName: string
  studentEmail: string
  attemptNumber: number
  status: SubmissionStatus
  submittedAtUtc: string
  isLate: boolean
  score: number | null
  passedTests: number | null
  totalTests: number | null
}

export interface TestResult {
  orderIndex: number
  isHidden: boolean
  status: TestResultStatus
  executionTimeMs: number | null
  memoryUsedKb: number | null
  input: string | null
  expectedOutput: string | null
  actualOutput: string | null
  errorOutput: string | null
}

export interface Grade {
  autoScore: number
  overrideScore: number | null
  finalScore: number
  maxScore: number
  passedTests: number
  totalTests: number
  teacherComment: string | null
  gradedAtUtc: string
}

export interface SubmissionDetails {
  id: string
  assignmentId: string
  assignmentTitle: string
  studentId: string
  studentName: string
  attemptNumber: number
  language: ProgrammingLanguage
  status: SubmissionStatus
  submittedAtUtc: string
  isLate: boolean
  sourceCode: string
  errorMessage: string | null
  grade: Grade | null
  results: TestResult[]
}

export interface RunResult {
  orderIndex: number | null
  input: string
  expectedOutput: string | null
  status: TestResultStatus | null
  stdout: string | null
  stderr: string | null
  timeMs: number | null
  memoryKb: number | null
}

export type AiFeedbackStatus = 'Pending' | 'Running' | 'Ready' | 'Failed'
export type UiLanguage = 'uz' | 'ru' | 'en'

export interface AiFeedback {
  id: string
  status: AiFeedbackStatus
  provider: string
  model: string
  language: UiLanguage
  explanation: string | null
  suggestions: string[]
  errorMessage: string | null
  createdAtUtc: string
  completedAtUtc: string | null
}

export interface AiFeedbackList {
  enabled: boolean
  canRequest: boolean
  cannotRequestReason: string | null
  remainingToday: number
  items: AiFeedback[]
}

export type NotificationType = 'System' | 'AssignmentPublished' | 'DeadlineReminder' | 'SubmissionGraded' | 'FeedbackReady'

export interface AppNotification {
  id: string
  type: NotificationType
  title: string
  message: string
  link: string | null
  isRead: boolean
  createdAtUtc: string
}

export interface NotificationPage {
  items: AppNotification[]
  total: number
  unreadCount: number
  page: number
  pageSize: number
}

export interface DailyCount {
  date: string
  count: number
}

export interface Overview {
  students: number
  teachers: number
  subjects: number
  groups: number
  publishedAssignments: number
  totalSubmissions: number
  submissionsLast7Days: number
  queueLength: number
  aiRequestsLast7Days: number
  averageScorePercent: number | null
  submissionsPerDay: DailyCount[]
  generatedAtUtc: string
}

export interface AssignmentStatistics {
  assignmentId: string
  title: string
  maxScore: number
  assignedStudents: number
  submittedStudents: number
  totalSubmissions: number
  averageScore: number | null
  medianScore: number | null
  highestScore: number | null
  lowestScore: number | null
  fullScoreCount: number
  lateSubmissions: number
  scoreDistribution: { label: string; count: number }[]
  tests: { orderIndex: number; isHidden: boolean; attempts: number; passed: number; passRate: number }[]
  failureReasons: { status: TestResultStatus; count: number }[]
}

export interface StudentGradeRow {
  studentId: string
  fullName: string
  email: string
  groups: string
  attempts: number
  bestScore: number | null
  maxScore: number
  lastSubmittedAtUtc: string | null
  bestSubmissionId: string | null
}

export interface AssignmentGrades {
  assignmentId: string
  title: string
  subjectName: string
  maxScore: number
  rows: StudentGradeRow[]
}

export interface GroupRating {
  groupId: string
  groupName: string
  maxTotal: number
  assignments: { id: string; title: string; subjectName: string; maxScore: number }[]
  rows: { rank: number; studentId: string; fullName: string; scores: (number | null)[]; total: number; percent: number; completed: number }[]
}

export interface StudentStatistics {
  assignments: number
  completed: number
  totalSubmissions: number
  earnedScore: number
  maxScore: number
  percent: number
  subjects: { subjectName: string; assignments: number; completed: number; earnedScore: number; maxScore: number; percent: number }[]
  ranks: { groupId: string; groupName: string; rank: number; of: number }[]
}

export type ReportFormat = 'xlsx' | 'pdf'

export interface AuditLog {
  id: string
  createdAtUtc: string
  userId: string | null
  userEmail: string | null
  action: string
  entityName: string | null
  entityId: string | null
  details: string | null
  ipAddress: string | null
}
