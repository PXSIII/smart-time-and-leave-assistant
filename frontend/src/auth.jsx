import { createContext, useCallback, useContext, useEffect, useState } from 'react'
import { get, post, setToken, getToken, setUnauthorizedHandler } from './api'

const AuthContext = createContext(null)

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null)
  const [loading, setLoading] = useState(true)

  const clear = useCallback(() => { setToken(null); setUser(null) }, [])

  useEffect(() => {
    // Session expired / logged out elsewhere → back to login
    setUnauthorizedHandler(() => { clear(); window.location.assign('#/login?expired=1') })
    if (!getToken()) { setLoading(false); return }
    get('/auth/me').then(setUser).catch(clear).finally(() => setLoading(false))
  }, [clear])

  const login = async (email, password) => {
    const res = await post('/auth/login', { email, password })
    setToken(res.token)
    setUser(res.user)
    return res.user
  }

  const logout = async () => {
    try { await post('/auth/logout') } catch { /* already ended */ }
    clear()
  }

  const hasRole = (...roles) => !!user && roles.some((r) => user.roles.includes(r))

  return <AuthContext.Provider value={{ user, loading, login, logout, hasRole }}>{children}</AuthContext.Provider>
}

export const useAuth = () => useContext(AuthContext)

/** Role → home page. Users with several roles land on their most specific one. */
export function homeFor(user) {
  const r = user?.roles || []
  if (r.includes('HRAdmin')) return '/hr/employees'
  if (r.includes('ITAdmin')) return '/it/access-requests'
  if (r.includes('ProjectManager')) return '/projects'
  if (r.includes('Leadership')) return '/overview'
  if (r.includes('Manager')) return '/approvals'
  return '/timesheet'
}
