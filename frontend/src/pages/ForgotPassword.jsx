import { useState } from 'react'
import { Link } from 'react-router-dom'
import { post } from '../api'
import { Alert, Field } from '../components/ui'

export default function ForgotPassword() {
  const [email, setEmail] = useState('')
  const [msg, setMsg] = useState('')
  const [error, setError] = useState('')

  const submit = async (e) => {
    e.preventDefault()
    setError(''); setMsg('')
    try {
      const r = await post('/auth/forgot-password', { email })
      setMsg(r.message)
    } catch (err) { setError(err.message) }
  }

  return (
    <div className="auth-page">
      <form className="card auth-card" onSubmit={submit} noValidate>
        <h1>Forgot password</h1>
        <p className="muted">Enter your email and we'll send you a reset link.</p>
        <Alert>{error}</Alert>
        <Alert type="success">{msg}</Alert>
        <Field label="Email" required><input type="email" value={email} onChange={(e) => setEmail(e.target.value)} /></Field>
        <button className="btn primary" style={{ width: '100%' }}>Send reset link</button>
        <p className="small" style={{ marginTop: 12 }}><Link to="/login">Back to log in</Link></p>
      </form>
    </div>
  )
}
