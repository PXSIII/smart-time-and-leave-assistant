import { Navigate, Route, Routes } from 'react-router-dom'
import { useAuth, homeFor } from './auth'
import Layout from './components/Layout'
import Login from './pages/Login'
import ForgotPassword from './pages/ForgotPassword'
import ResetPassword from './pages/ResetPassword'
import Notifications from './pages/Notifications'
import Timesheet from './pages/employee/Timesheet'
import MyTimesheets from './pages/employee/MyTimesheets'
import Tools from './pages/employee/Tools'
import Approvals from './pages/manager/Approvals'
import ApprovalDetail from './pages/manager/ApprovalDetail'
import Projects from './pages/pm/Projects'
import ProjectDetail from './pages/pm/ProjectDetail'
import OrgSetup from './pages/hr/OrgSetup'
import Employees from './pages/hr/Employees'
import EmployeeNew from './pages/hr/EmployeeNew'
import EmployeeDetail from './pages/hr/EmployeeDetail'
import AccessRequests from './pages/it/AccessRequests'
import Overview from './pages/leadership/Overview'

/** Route guard: must be logged in, and (optionally) hold one of the roles. The API checks again on the server. */
function Protected({ roles, children }) {
  const { user, loading, hasRole } = useAuth()
  if (loading) return <div className="center muted">Loading…</div>
  if (!user) return <Navigate to="/login" replace />
  if (roles && !hasRole(...roles)) return <Layout><div className="card"><h2>Access denied</h2><p>You don't have permission to open this page.</p></div></Layout>
  return <Layout>{children}</Layout>
}

export default function App() {
  const { user, loading } = useAuth()
  return (
    <Routes>
      <Route path="/login" element={<Login />} />
      <Route path="/forgot-password" element={<ForgotPassword />} />
      <Route path="/reset-password" element={<ResetPassword />} />

      <Route path="/notifications" element={<Protected><Notifications /></Protected>} />

      <Route path="/timesheet" element={<Protected roles={['Employee']}><Timesheet /></Protected>} />
      <Route path="/my-timesheets" element={<Protected roles={['Employee']}><MyTimesheets /></Protected>} />
      <Route path="/tools" element={<Protected roles={['Employee']}><Tools /></Protected>} />

      <Route path="/approvals" element={<Protected roles={['Manager']}><Approvals /></Protected>} />
      <Route path="/approvals/:id" element={<Protected roles={['Manager']}><ApprovalDetail /></Protected>} />

      <Route path="/projects" element={<Protected roles={['ProjectManager', 'HRAdmin']}><Projects /></Protected>} />
      <Route path="/projects/:id" element={<Protected roles={['ProjectManager', 'HRAdmin']}><ProjectDetail /></Protected>} />

      <Route path="/hr/setup" element={<Protected roles={['HRAdmin']}><OrgSetup /></Protected>} />
      <Route path="/hr/employees" element={<Protected roles={['HRAdmin']}><Employees /></Protected>} />
      <Route path="/hr/employees/new" element={<Protected roles={['HRAdmin']}><EmployeeNew /></Protected>} />
      <Route path="/hr/employees/:id" element={<Protected roles={['HRAdmin']}><EmployeeDetail /></Protected>} />

      <Route path="/it/access-requests" element={<Protected roles={['ITAdmin']}><AccessRequests /></Protected>} />
      <Route path="/overview" element={<Protected roles={['Leadership']}><Overview /></Protected>} />

      <Route path="*" element={loading ? null : <Navigate to={user ? homeFor(user) : '/login'} replace />} />
    </Routes>
  )
}
