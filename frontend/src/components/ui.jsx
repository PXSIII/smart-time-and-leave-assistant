
import { useCallback, useEffect, useState } from 'react'
import { X, CheckCircle2, AlertCircle, Info, AlertTriangle } from 'lucide-react'

const STATUS_CLASS = {
  Draft: 'grey',
  Submitted: 'amber',
  Approved: 'green',
  Rejected: 'red',
  PendingAccess: 'amber',
  Active: 'green',
  Removed: 'grey',
  Exited: 'grey',
  Planned: 'grey',
  OnHold: 'amber',
  Completed: 'green'
}

const STATUS_TEXT = {
  PendingAccess: 'Pending access',
  OnHold: 'On hold'
}

export function Alert({ type = 'error', children, onClose }) {
  if (!children) return null

  const icons = {
    error: AlertCircle,
    success: CheckCircle2,
    warning: AlertTriangle,
    info: Info
  }

  const Icon = icons[type] || AlertCircle

  return (
    <div className={`alert ${type}`} role={type === 'error' ? 'alert' : 'status'}>
      <Icon size={17} />

      <span style={{ flex: 1 }}>{children}</span>

      {onClose && (
        <button className="icon-btn" onClick={onClose} aria-label="Dismiss">
          <X size={16} />
        </button>
      )}
    </div>
  )
}

export function Field({ label, children, hint, required }) {
  return (
    <label className="field">
      <span className="label">
        {label}
        {required && <span className="req"> *</span>}
      </span>

      {children}

      {hint && <span className="hint">{hint}</span>}
    </label>
  )
}

export function Status({ value }) {
  return (
    <span className={`pill ${STATUS_CLASS[value] || 'grey'}`}>
      {STATUS_TEXT[value] || value}
    </span>
  )
}

export function useLoad(fn, deps = []) {
  const [state, setState] = useState({
    data: null,
    error: null,
    loading: true
  })

  // eslint-disable-next-line react-hooks/exhaustive-deps
  const load = useCallback(fn, deps)

  const reload = useCallback(() => {
    setState(s => ({ ...s, loading: true }))

    return load()
      .then(data => setState({
        data,
        error: null,
        loading: false
      }))
      .catch(e => setState({
        data: null,
        error: e.message,
        loading: false
      }))
  }, [load])

  useEffect(() => {
    reload()
  }, [reload])

  return {
    ...state,
    reload,
    setData: data => setState(s => ({ ...s, data }))
  }
}

export function Loading({ error, loading }) {
  if (error) return <Alert type="error">{error}</Alert>

  if (loading) {
    return (
      <div className="card muted">
        Loading...
      </div>
    )
  }

  return null
}

export function Modal({ title, children, onClose }) {
  return (
    <div className="modal-backdrop" onClick={onClose}>
      <div
        className="modal"
        role="dialog"
        aria-label={title}
        onClick={e => e.stopPropagation()}
      >
        <div className="row between">
          <h3>{title}</h3>

          <button
            className="icon-btn"
            onClick={onClose}
            aria-label="Close"
          >
            <X size={18} />
          </button>
        </div>

        {children}
      </div>
    </div>
  )
}

export const hours = n =>
  `${Number(n || 0).toFixed(Number(n) % 1 === 0 ? 0 : 2)} h`
