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
  topic: string | null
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
  topic?: string | null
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

export type NotificationType =
  | 'System'
  | 'AssignmentPublished'
  | 'DeadlineReminder'
  | 'SubmissionGraded'
  | 'FeedbackReady'
  | 'EventReminder'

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

// ---------- Kengaytirilgan analitika ----------

export interface Analytics {
  summary: { assignments: number; students: number; submissions: number; averagePercent: number | null; completionRate: number }
  topics: {
    topic: string | null
    assignments: number
    results: number
    averagePercent: number | null
    failedTests: number
    failedTestRate: number
    mostCommonError: TestResultStatus | null
  }[]
  assignments: {
    assignmentId: string
    title: string
    subjectName: string
    topic: string | null
    declaredDifficulty: AssignmentDifficulty
    actualDifficulty: AssignmentDifficulty | null
    assignedStudents: number
    submittedStudents: number
    averagePercent: number | null
    fullScoreRate: number | null
    averageAttempts: number
  }[]
  hardestTests: {
    assignmentId: string
    assignmentTitle: string
    orderIndex: number
    isHidden: boolean
    attempts: number
    passed: number
    passRate: number
    mostCommonError: TestResultStatus | null
  }[]
  groups: {
    groupId: string
    groupName: string
    students: number
    assignments: number
    averagePercent: number | null
    completionRate: number
    fullScores: number
  }[]
  generatedAtUtc: string
}

// ---------- Kod o'xshashligi ----------

export type SimilarityLevel = 'Medium' | 'High'

export interface SimilarityStudent {
  studentId: string
  fullName: string
  submissionId: string
  attemptNumber: number
  submittedAtUtc: string
}

export interface SimilarityPair {
  first: SimilarityStudent
  second: SimilarityStudent
  similarity: number
  matchedFragments: number
  level: SimilarityLevel
}

export interface SimilarityReport {
  assignmentId: string
  title: string
  comparedSubmissions: number
  skippedShort: number
  minSimilarity: number
  pairs: SimilarityPair[]
  generatedAtUtc: string
}

export interface LineRange {
  start: number
  end: number
}

export interface SimilarityComparison {
  first: SimilarityStudent
  second: SimilarityStudent
  firstSource: string
  secondSource: string
  firstLines: LineRange[]
  secondLines: LineRange[]
  similarity: number
}

// ---------- Gamifikatsiya ----------

export type BadgeCode =
  | 'first_steps'
  | 'first_full_score'
  | 'persistent'
  | 'perfectionist'
  | 'first_try'
  | 'punctual'
  | 'hard_nut'
  | 'never_give_up'
  | 'active_days'
  | 'marathoner'

export interface Badge {
  code: BadgeCode
  earned: boolean
  progress: number
  target: number
  earnedAtUtc: string | null
}

export interface Gamification {
  xp: number
  level: number
  levelStartXp: number
  nextLevelXp: number
  completedAssignments: number
  totalAssignments: number
  fullScores: number
  currentStreakDays: number
  badges: Badge[]
  recent: {
    assignmentId: string
    title: string
    subjectName: string
    score: number
    maxScore: number
    percent: number
    xp: number
    completedAtUtc: string
  }[]
}

// ---------- Kalendar ----------

export type CalendarEventType = 'Lesson' | 'Exam' | 'Reminder' | 'Other'
export type CalendarItemKind = 'Deadline' | CalendarEventType

export interface CalendarItem {
  id: string
  kind: CalendarItemKind
  title: string
  description: string | null
  startsAtUtc: string
  endsAtUtc: string | null
  eventId: string | null
  assignmentId: string | null
  groupId: string | null
  groupName: string | null
  subjectId: string | null
  subjectName: string | null
  isPersonal: boolean
  canEdit: boolean
  completed: boolean | null
}

export interface CalendarEvent {
  id: string
  title: string
  description: string | null
  type: CalendarEventType
  startsAtUtc: string
  endsAtUtc: string | null
  groupId: string | null
  groupName: string | null
  subjectId: string | null
  subjectName: string | null
  createdById: string
  createdAtUtc: string
}

export interface SaveCalendarEvent {
  title: string
  description: string | null
  type: CalendarEventType
  startsAtUtc: string
  endsAtUtc: string | null
  groupId: string | null
  subjectId: string | null
}
