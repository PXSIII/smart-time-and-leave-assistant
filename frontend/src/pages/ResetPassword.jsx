import { useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { post } from '../api'
import { Alert, Field } from '../components/ui'

/** Used for both "reset password" and first-time account activation (?activate=1). */
export default function ResetPassword() {
  const [params] = useSearchParams()
  const token = params.get('token') || ''
  const activating = params.get('activate') === '1'
  const [pw, setPw] = useState('')
  const [confirm, setConfirm] = useState('')
  const [msg, setMsg] = useState('')
  const [error, setError] = useState(token ? '' : 'This link is invalid.')

  const submit = async (e) => {
    e.preventDefault()
    setError('')
    if (pw !== confirm) { setError('Passwords do not match.'); return }
    try {
      const r = await post('/auth/reset-password', { token, newPassword: pw, confirmPassword: confirm })
      setMsg(r.message)
    } catch (err) { setError(err.message) }
  }

  return (
    <div className="auth-page">
      <form className="card auth-card" onSubmit={submit} noValidate>
        <h1>{activating ? 'Activate your account' : 'Set a new password'}</h1>
        <p className="muted small">At least 8 characters, with an uppercase letter, a lowercase letter and a number.</p>
        <Alert>{error}</Alert>
        {msg ? (
          <>
            <Alert type="success">{msg}</Alert>
            <Link className="btn primary" to="/login">Go to log in</Link>
          </>
        ) : (
          <>
            <Field label="New password" required><input type="password" autoComplete="new-password" value={pw} onChange={(e) => setPw(e.target.value)} /></Field>
            <Field label="Confirm password" required><input type="password" autoComplete="new-password" value={confirm} onChange={(e) => setConfirm(e.target.value)} /></Field>
            <button className="btn primary" style={{ width: '100%' }} disabled={!token}>Save password</button>
          </>
        )}
      </form>
    </div>
  )
}
