import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { post, isoDate } from '../../api'
import { Alert, Field, Loading, hours } from '../../components/ui'
import { useOrgOptions, EXTRA_ROLES } from './useOrgOptions'

/** PB-03: add a new employee. Creates the user account and emails an activation link. */
export default function EmployeeNew() {
  const navigate = useNavigate()
  const opts = useOrgOptions()
  const [f, setF] = useState({
    employeeCode: '', fullName: '', email: '', phone: '', departmentId: '', teamId: '', jobRoleId: '',
    employmentTypeId: '', workScheduleId: '', managerId: '', joinDate: isoDate(new Date()), extraRoles: []
  })
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const set = (k) => (e) => setF({ ...f, [k]: e.target.value, ...(k === 'departmentId' ? { teamId: '', jobRoleId: '' } : {}) })

  if (!opts.data) return <Loading error={opts.error} loading={opts.loading} />
  const o = opts.data
  const dept = o.departments.find((d) => d.id === Number(f.departmentId))
  const roles = o.jobRoles.filter((j) => j.departmentId === Number(f.departmentId))
  const schedule = o.schedules.find((s) => s.id === Number(f.workScheduleId))

  const submit = async (e) => {
    e.preventDefault()
    setError('')
    const required = ['employeeCode', 'fullName', 'email', 'departmentId', 'jobRoleId', 'employmentTypeId', 'workScheduleId', 'joinDate']
    if (required.some((k) => !String(f[k]).trim())) { setError('Please fill in all required fields.'); return }
    if (!/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(f.email)) { setError('Enter a valid email address.'); return }
    setBusy(true)
    try {
      const num = (v) => (v ? Number(v) : null)
      const r = await post('/employees', {
        ...f, departmentId: Number(f.departmentId), teamId: num(f.teamId), jobRoleId: Number(f.jobRoleId),
        employmentTypeId: Number(f.employmentTypeId), workScheduleId: Number(f.workScheduleId), managerId: num(f.managerId),
        phone: f.phone || null
      })
      navigate(`/hr/employees/${r.id}`, { state: { message: `${r.message} Expected weekly hours: ${hours(r.expectedWeeklyHours)}.` } })
    } catch (err) { setError(err.message) } finally { setBusy(false) }
  }

  return (
    <div>
      <p><Link to="/hr/employees">← Employees</Link></p>
      <h1>Add employee</h1>
      <form className="card" onSubmit={submit} noValidate>
        <Alert>{error}</Alert>
        <h3>Personal details</h3>
        <div className="grid">
          <Field label="Employee ID" required><input value={f.employeeCode} onChange={set('employeeCode')} /></Field>
          <Field label="Full name" required><input value={f.fullName} onChange={set('fullName')} /></Field>
          <Field label="Work email" hint="Used as the login username." required><input type="email" value={f.email} onChange={set('email')} /></Field>
          <Field label="Phone"><input value={f.phone} onChange={set('phone')} /></Field>
        </div>
        <h3>Job details</h3>
        <div className="grid">
          <Field label="Department" required>
            <select value={f.departmentId} onChange={set('departmentId')}><option value="">Select…</option>{o.departments.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}</select>
          </Field>
          <Field label="Team">
            <select value={f.teamId} onChange={set('teamId')} disabled={!dept}><option value="">—</option>{dept?.teams.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}</select>
          </Field>
          <Field label="Job role" required>
            <select value={f.jobRoleId} onChange={set('jobRoleId')} disabled={!dept}>
              <option value="">Select…</option>
              {roles.map((j) => <option key={j.id} value={j.id} disabled={j.open === 0}>{j.title} ({j.open === 0 ? 'no open position' : `${j.open} open`})</option>)}
            </select>
          </Field>
          <Field label="Reporting manager">
            <select value={f.managerId} onChange={set('managerId')}><option value="">—</option>{o.managers.map((m) => <option key={m.id} value={m.id}>{m.fullName}</option>)}</select>
          </Field>
          <Field label="Employment type" required>
            <select value={f.employmentTypeId} onChange={set('employmentTypeId')}><option value="">Select…</option>{o.types.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}</select>
          </Field>
          <Field label="Work schedule" required hint={schedule ? `${hours(schedule.expectedWeeklyHours)} expected per week` : null}>
            <select value={f.workScheduleId} onChange={set('workScheduleId')}><option value="">Select…</option>{o.schedules.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select>
          </Field>
          <Field label="Start date" required><input type="date" value={f.joinDate} onChange={set('joinDate')} /></Field>
        </div>
        <h3>System access</h3>
        <p className="muted small">Everyone gets the Employee role. Add other roles only if needed.</p>
        <div className="row gap wrap" style={{ marginBottom: 14 }}>
          {EXTRA_ROLES.map(([r, label]) => (
            <label key={r} className="row gap"><input type="checkbox" checked={f.extraRoles.includes(r)}
              onChange={(e) => setF({ ...f, extraRoles: e.target.checked ? [...f.extraRoles, r] : f.extraRoles.filter((x) => x !== r) })} />{label}</label>
          ))}
        </div>
        <button className="btn primary" disabled={busy}>{busy ? 'Saving…' : 'Save employee'}</button>
      </form>
    </div>
  )
}
