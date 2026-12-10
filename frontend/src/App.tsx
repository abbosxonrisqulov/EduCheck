import { BrowserRouter, Route, Routes } from 'react-router'
import { RequireAuth } from './components/RequireAuth'
import { AuthLayout } from './layouts/AuthLayout'
import { DashboardLayout } from './layouts/DashboardLayout'
import { UsersPage } from './pages/admin/UsersPage'
import { LoginPage } from './pages/auth/LoginPage'
import { RegisterPage } from './pages/auth/RegisterPage'
import { DashboardPage } from './pages/DashboardPage'
import { NotFoundPage } from './pages/NotFoundPage'
import { MyAssignmentsPage } from './pages/student/MyAssignmentsPage'
import { StudentAssignmentPage } from './pages/student/StudentAssignmentPage'
import { SubmissionDetailsPage } from './pages/SubmissionDetailsPage'
import { AssignmentEditPage } from './pages/teacher/AssignmentEditPage'
import { AssignmentsPage } from './pages/teacher/AssignmentsPage'
import { GroupDetailsPage } from './pages/teacher/GroupDetailsPage'
import { GroupsPage } from './pages/teacher/GroupsPage'
import { SubjectsPage } from './pages/teacher/SubjectsPage'
import { AuthProvider } from './store/AuthProvider'
import { AuditLogPage } from './pages/admin/AuditLogPage'
import { NotificationsPage } from './pages/common/NotificationsPage'
import { StudentResultsPage } from './pages/statistics/StudentResultsPage'
import { TeacherStatisticsPage } from './pages/statistics/TeacherStatisticsPage'
import { AnalyticsPage } from './pages/analytics/AnalyticsPage'
import { SimilarityPage } from './pages/analytics/SimilarityPage'
import { AchievementsPage } from './pages/student/AchievementsPage'
import { CalendarPage } from './pages/calendar/CalendarPage'

export default function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <Routes>
          <Route element={<AuthLayout />}>
            <Route path="/login" element={<LoginPage />} />
            <Route path="/register" element={<RegisterPage />} />
          </Route>

          <Route element={<RequireAuth />}>
            <Route element={<DashboardLayout />}>
              <Route index element={<DashboardPage />} />

              <Route path="admin" element={<RequireAuth roles={['Admin']} />}>
                <Route path="users" element={<UsersPage />} />
                <Route path="audit" element={<AuditLogPage />} />
              </Route>

              <Route path="teacher" element={<RequireAuth roles={['Admin', 'Teacher']} />}>
                <Route path="subjects" element={<SubjectsPage />} />
                <Route path="groups" element={<GroupsPage />} />
                <Route path="groups/:id" element={<GroupDetailsPage />} />
                <Route path="assignments" element={<AssignmentsPage />} />
                <Route path="assignments/new" element={<AssignmentEditPage />} />
                <Route path="assignments/:id" element={<AssignmentEditPage />} />
                <Route path="statistics" element={<TeacherStatisticsPage />} />
                <Route path="analytics" element={<AnalyticsPage />} />
                <Route path="similarity" element={<SimilarityPage />} />
              </Route>

              <Route path="student" element={<RequireAuth roles={['Student']} />}>
                <Route path="assignments" element={<MyAssignmentsPage />} />
                <Route path="assignments/:id" element={<StudentAssignmentPage />} />
                <Route path="results" element={<StudentResultsPage />} />
                <Route path="achievements" element={<AchievementsPage />} />
              </Route>

              <Route path="submissions/:id" element={<SubmissionDetailsPage />} />
              <Route path="notifications" element={<NotificationsPage />} />
              <Route path="calendar" element={<CalendarPage />} />

              <Route path="*" element={<NotFoundPage />} />
            </Route>
          </Route>
        </Routes>
      </BrowserRouter>
    </AuthProvider>
  )
}
