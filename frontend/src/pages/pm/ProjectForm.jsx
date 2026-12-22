import { useState } from 'react'
import { isoDate } from '../../api'
import { Alert, Field } from '../../components/ui'

export const emptyProject = () => ({
  code: '', name: '', description: '', client: '', isBillable: true, startDate: isoDate(new Date()), endDate: '', status: 'Active'
})

export default function ProjectForm({ initial, submitLabel, onSubmit, onCancel }) {
  const [f, setF] = useState({ ...initial, endDate: initial.endDate || '', description: initial.description || '', client: initial.client || '' })
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const set = (k) => (e) => setF({ ...f, [k]: e.target.type === 'checkbox' ? e.target.checked : e.target.value })

  const submit = async (e) => {
    e.preventDefault()
    setError('')
    if (!f.code.trim() || !f.name.trim()) { setError('Project code and name are required.'); return }
    if (!f.startDate) { setError('Start date is required.'); return }
    if (f.endDate && f.endDate < f.startDate) { setError('End date must be on or after the start date.'); return }
    setBusy(true)
    try {
      await onSubmit({ ...f, endDate: f.endDate || null, client: f.client || null, description: f.description || null })
    } catch (err) { setError(err.message) } finally { setBusy(false) }
  }

  return (
    <form onSubmit={submit} noValidate>
      <Alert>{error}</Alert>
      <div className="grid">
        <Field label="Project code" required><input value={f.code} maxLength={20} onChange={set('code')} /></Field>
        <Field label="Project name" required><input value={f.name} maxLength={150} onChange={set('name')} /></Field>
      </div>
      <Field label="Description"><textarea value={f.description} maxLength={1000} onChange={set('description')} /></Field>
      <div className="grid">
        <Field label="Client"><input value={f.client} maxLength={150} onChange={set('client')} /></Field>
        <Field label="Status">
          <select value={f.status} onChange={set('status')}>
            <option value="Planned">Planned</option><option value="Active">Active</option>
            <option value="OnHold">On hold</option><option value="Completed">Completed</option>
          </select>
        </Field>
        <Field label="Start date" required><input type="date" value={f.startDate} onChange={set('startDate')} /></Field>
        <Field label="End date"><input type="date" value={f.endDate} onChange={set('endDate')} /></Field>
      </div>
      <label className="row gap" style={{ marginBottom: 14 }}><input type="checkbox" checked={f.isBillable} onChange={set('isBillable')} /> Billable project</label>
      <div className="row gap">
        <button className="btn primary" disabled={busy}>{submitLabel}</button>
        {onCancel && <button type="button" className="btn" onClick={onCancel}>Cancel</button>}
      </div>
    </form>
  )
}
