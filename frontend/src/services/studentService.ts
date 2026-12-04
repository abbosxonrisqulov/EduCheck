import type {
  AiFeedback,
  AiFeedbackList,
  RunResult,
  StudentAssignment,
  StudentAssignmentDetails,
  SubmissionDetails,
  SubmissionSummary,
  TeacherSubmission,
  UiLanguage,
} from '../types/api'
import { api } from './apiClient'

export const studentService = {
  listAssignments: () => api.get<StudentAssignment[]>('/student/assignments').then((r) => r.data),
  getAssignment: (id: string) => api.get<StudentAssignmentDetails>(`/student/assignments/${id}`).then((r) => r.data),
  listSubmissions: (id: string) =>
    api.get<SubmissionSummary[]>(`/student/assignments/${id}/submissions`).then((r) => r.data),
  submit: (id: string, sourceCode: string) =>
    api.post<SubmissionSummary>(`/student/assignments/${id}/submissions`, { sourceCode }).then((r) => r.data),
  run: (id: string, sourceCode: string, customInput: string | null) =>
    api.post<RunResult[]>(`/student/assignments/${id}/run`, { sourceCode, customInput }).then((r) => r.data),
}

export const submissionsService = {
  get: (id: string) => api.get<SubmissionDetails>(`/submissions/${id}`).then((r) => r.data),
  overrideGrade: (id: string, overrideScore: number | null, comment: string | null) =>
    api.put<SubmissionDetails>(`/submissions/${id}/grade`, { overrideScore, comment }).then((r) => r.data),
  regrade: (id: string) => api.post<SubmissionDetails>(`/submissions/${id}/regrade`).then((r) => r.data),
  listForAssignment: (assignmentId: string) =>
    api.get<TeacherSubmission[]>(`/assignments/${assignmentId}/submissions`).then((r) => r.data),
  listAiFeedback: (id: string) => api.get<AiFeedbackList>(`/submissions/${id}/ai-feedback`).then((r) => r.data),
  requestAiFeedback: (id: string, language: UiLanguage) =>
    api.post<AiFeedback>(`/submissions/${id}/ai-feedback`, { language }).then((r) => r.data),
}
