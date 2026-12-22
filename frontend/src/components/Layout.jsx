
import { useEffect, useState } from 'react'
import { NavLink, useLocation, useNavigate } from 'react-router-dom'
import {
  LayoutDashboard,
  Users,
  Settings,
  FolderKanban,
  Clock,
  CalendarDays,
  Wrench,
  CheckSquare,
  ShieldCheck,
  Bell,
  LogOut,
  Sun,
  Moon,
  Menu,
  X,
  BriefcaseBusiness
} from 'lucide-react'

import { useAuth } from '../auth'
import { get } from '../api'

const ROLE_LABEL = {
  Employee: 'Employee',
  Manager: 'Manager',
  ProjectManager: 'Project Manager',
  HRAdmin: 'HR Admin',
  ITAdmin: 'IT Admin',
  Leadership: 'Leadership'
}

const SECTIONS = [
  {
    role: 'HRAdmin',
    title: 'People',
    links: [
      { to: '/hr/employees', label: 'Employees', icon: Users },
      { to: '/hr/setup', label: 'Organisation', icon: Settings },
      { to: '/projects', label: 'All projects', icon: FolderKanban }
    ]
  },
  {
    role: 'ITAdmin',
    title: 'Administration',
    links: [
      { to: '/it/access-requests', label: 'Access requests', icon: ShieldCheck }
    ]
  },
  {
    role: 'ProjectManager',
    title: 'Workspace',
    links: [
      { to: '/projects', label: 'My projects', icon: BriefcaseBusiness }
    ]
  },
  {
    role: 'Manager',
    title: 'Team management',
    links: [
      { to: '/approvals', label: 'Approvals', icon: CheckSquare }
    ]
  },
  {
    role: 'Leadership',
    title: 'Overview',
    links: [
      { to: '/overview', label: 'Dashboard', icon: LayoutDashboard }
    ]
  },
  {
    role: 'Employee',
    title: 'My workspace',
    links: [
      { to: '/timesheet', label: 'Weekly timesheet', icon: Clock },
      { to: '/my-timesheets', label: 'My timesheets', icon: CalendarDays },
      { to: '/tools', label: 'Connected tools', icon: Wrench }
    ]
  }
]

export default function Layout({ children }) {
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()

  const [unread, setUnread] = useState(0)
  const [sidebarOpen, setSidebarOpen] = useState(false)

  const [darkMode, setDarkMode] = useState(
    () => localStorage.getItem('smarttime-theme') !== 'light'
  )

  useEffect(() => {
    document.documentElement.setAttribute(
      'data-theme',
      darkMode ? 'dark' : 'light'
    )

    localStorage.setItem(
      'smarttime-theme',
      darkMode ? 'dark' : 'light'
    )
  }, [darkMode])

  useEffect(() => {
    get('/notifications')
      .then((r) => setUnread(r.unread))
      .catch(() => {})
  }, [location.pathname])

  useEffect(() => {
    setSidebarOpen(false)
  }, [location.pathname])

  const sections = SECTIONS
    .filter((s) => user.roles.includes(s.role))
    .filter(
      (s, i, arr) =>
        !(s.role === 'ProjectManager' &&
          arr.some((x) => x.role === 'HRAdmin'))
    )

  return (
    <div className="shell">

      {sidebarOpen && (
        <div
          className="sidebar-overlay"
          onClick={() => setSidebarOpen(false)}
        />
      )}

      <aside className={`sidebar ${sidebarOpen ? 'sidebar-open' : ''}`}>

        <div className="brand-area">
          <div className="brand-icon">
            <Clock size={21} />
          </div>

          <div className="brand">
            Smart<span>Time</span>
            <small>WORKFORCE MANAGEMENT</small>
          </div>

          <button
            className="icon-btn sidebar-close"
            onClick={() => setSidebarOpen(false)}
            aria-label="Close navigation"
          >
            <X size={18} />
          </button>
        </div>

        <div className="workspace-label">
          WORKSPACE
        </div>

        <nav className="sidebar-nav">

          {sections.map((section) => (
            <div key={section.role} className="navgroup">

              <div className="navtitle">
                {section.title}
              </div>

              {section.links.map(({ to, label, icon: Icon }) => (
                <NavLink
                  key={to}
                  to={to}
                  end
                  className={({ isActive }) =>
                    `nav-link ${isActive ? 'active' : ''}`
                  }
                >
                  <Icon size={18} strokeWidth={1.8} />
                  <span>{label}</span>
                </NavLink>
              ))}

            </div>
          ))}

        </nav>

        <div className="sidebar-bottom">
          <div className="sidebar-user">
            <div className="user-avatar">
              {user.name?.charAt(0).toUpperCase()}
            </div>

            <div className="user-details">
              <strong>{user.name}</strong>
              <span>
                {user.roles.map(r => ROLE_LABEL[r]).join(' · ')}
              </span>
            </div>
          </div>
        </div>

      </aside>

      <div className="main">

        <header className="topbar">

          <div className="topbar-left">

            <button
              className="icon-btn mobile-menu"
              onClick={() => setSidebarOpen(true)}
              aria-label="Open navigation"
            >
              <Menu size={20} />
            </button>

            <div>
              <div className="breadcrumb">
                SmartTime <span>/</span> Workspace
              </div>
              <div className="topbar-caption">
                Manage your work, time and productivity.
              </div>
            </div>

          </div>

          <div className="topbar-actions">

            <button
              className="icon-btn"
              onClick={() => setDarkMode(!darkMode)}
              title={darkMode ? 'Switch to light mode' : 'Switch to dark mode'}
              aria-label="Toggle colour theme"
            >
              {darkMode
                ? <Sun size={19} />
                : <Moon size={19} />
              }
            </button>

            <button
              className="icon-btn notification-btn"
              onClick={() => navigate('/notifications')}
              aria-label="Notifications"
            >
              <Bell size={19} />

              {unread > 0 && (
                <span className="notification-dot" />
              )}
            </button>

            <button
              className="logout-btn"
              onClick={async () => {
                await logout()
                navigate('/login')
              }}
            >
              <LogOut size={16} />
              <span>Sign out</span>
            </button>

          </div>

        </header>

        <main className="content">
          {children}
        </main>

      </div>

    </div>
  )
}
