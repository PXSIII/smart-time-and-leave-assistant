import { useState } from 'react'
import { Link, Navigate, useNavigate, useSearchParams } from 'react-router-dom'
import { useAuth, homeFor } from '../auth'
import { Alert, Field } from '../components/ui'

export default function Login() {
  const { user, login } = useAuth()
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState(params.get('expired') ? 'Your session has ended. Please log in again.' : '')
  const [busy, setBusy] = useState(false)

  if (user) return <Navigate to={homeFor(user)} replace />

  const submit = async (e) => {
    e.preventDefault()
    setError('')
    if (!email.trim() || !password) { setError('Email and password are required.'); return }
    setBusy(true)
    try {
      const u = await login(email.trim(), password)
      navigate(homeFor(u), { replace: true })
    } catch (err) {
      setError(err.message)
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="auth-page">
      <form className="card auth-card" onSubmit={submit} noValidate>
        <div className="brand">Smart<span>Time</span></div>
        <h1>Log in</h1>
        <p className="muted">Smart Time &amp; Leave Assistant</p>
        <Alert>{error}</Alert>
        <Field label="Email" required><input type="email" autoComplete="username" value={email} onChange={(e) => setEmail(e.target.value)} /></Field>
        <Field label="Password" required><input type="password" autoComplete="current-password" value={password} onChange={(e) => setPassword(e.target.value)} /></Field>
        <button className="btn primary" style={{ width: '100%' }} disabled={busy}>{busy ? 'Logging in…' : 'Log in'}</button>
        <p className="small" style={{ marginTop: 12 }}><Link to="/forgot-password">Forgot password?</Link></p>
      </form>
    </div>
  )
}
