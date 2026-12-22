import { useState } from 'react'
import { Link, useLocation, useParams } from 'react-router-dom'
import { get, put, post, fmtDate, fmtDateTime, isoDate } from '../../api'
import { Alert, Field, Loading, Modal, Status, useLoad, hours } from '../../components/ui'
import { useOrgOptions, EXTRA_ROLES } from './useOrgOptions'

const CHANGE_TYPES = [
  ['DetailsUpdate', 'Details update'], ['Promotion', 'Promotion'], ['Transfer', 'Transfer'],
  ['EmploymentTypeChange', 'Employment type change'], ['ScheduleChange', 'Work schedule change'], ['ManagerChange', 'Manager change']
]
const LABEL = Object.fromEntries([...CHANGE_TYPES, ['Exit', 'Exit']])

/** PB-03: view the record, update with change type + effective date, record exit, see history. */
export default function EmployeeDetail() {
  const { id } = useParams()
  const location = useLocation()
  const { data: e, error, loading, reload } = useLoad(() => get(`/employees/${id}`), [id])
  const [msg, setMsg] = useState({ type: 'success', text: location.state?.message || '' })
  const [mode, setMode] = useState(null) // 'update' | 'exit'

  if (!e) return <div><p><Link to="/hr/employees">← Employees</Link></p><Loading error={error} loading={loading} /></div>
  const exited = e.status === 'Exited'

  return (
    <div>
      <p><Link to="/hr/employees">← Employees</Link></p>
      <div className="row between wrap gap">
        <div><h1>{e.fullName}</h1><div className="muted">{e.employeeCode} · {e.email}</div></div>
        <div className="row gap">
          <Status value={e.status} />
          {!exited && <><button className="btn" onClick={() => setMode('update')}>Update record</button><button className="btn danger" onClick={() => setMode('exit')}>Record exit</button></>}
        </div>
      </div>
      <br />
      <Alert type={msg.type} onClose={() => setMsg({ text: '' })}>{msg.text}</Alert>
      {!e.accountActivated && !exited && <Alert type="info">The employee has not activated their account yet (activation link sent by email).</Alert>}

      <div className="grid">
        <div className="card">
          <h2>Job details</h2>
          {[['Department', e.department], ['Team', e.team || '—'], ['Job role', e.jobRole], ['Reporting manager', e.manager || '—'],
            ['Employment type', e.employmentType], ['Work schedule', `${e.workSchedule} (${hours(e.expectedWeeklyHours)}/week)`],
            ['Start date', fmtDate(e.joinDate)], ['Exit date', e.exitDate ? fmtDate(e.exitDate) : '—'], ['Phone', e.phone || '—']]
            .map(([k, v]) => <div key={k} className="row between" style={{ padding: '4px 0' }}><span className="muted">{k}</span><span>{v}</span></div>)}
        </div>
        <div className="card">
          <h2>System access</h2>
          <div className="row gap wrap">{e.roles.map((r) => <span key={r} className="pill grey">{r}</span>)}</div>
          <p className="small muted">Account {e.accountActive ? 'active' : 'deactivated'}.</p>
        </div>
      </div>

      <div className="card scroll">
        <h2>Change history</h2>
        <table>
          <thead><tr><th>Change</th><th>Details</th><th>Effective</th><th>Recorded</th></tr></thead>
          <tbody>
            {e.history.map((h) => <tr key={h.id}><td>{LABEL[h.changeType] || h.changeType}</td><td>{h.details}</td><td>{fmtDate(h.effectiveDate)}</td><td>{fmtDateTime(h.changedAt)}</td></tr>)}
          </tbody>
        </table>
      </div>

      {mode === 'update' && <UpdateModal emp={e} onClose={() => setMode(null)} onDone={(t) => { setMode(null); setMsg({ type: 'success', text: t }); reload() }} />}
      {mode === 'exit' && <ExitModal emp={e} onClose={() => setMode(null)} onDone={(t) => { setMode(null); setMsg({ type: 'success', text: t }); reload() }} />}
    </div>
  )
}

function UpdateModal({ emp, onClose, onDone }) {
  const opts = useOrgOptions()
  const [f, setF] = useState({
    changeType: 'DetailsUpdate', effectiveDate: isoDate(new Date()), fullName: emp.fullName, phone: emp.phone || '',
    departmentId: emp.departmentId, teamId: emp.teamId || '', jobRoleId: emp.jobRoleId, employmentTypeId: emp.employmentTypeId,
    workScheduleId: emp.workScheduleId, managerId: emp.managerId || '',
    extraRoles: emp.roles.filter((r) => r !== 'Employee')
  })
  const [error, setError] = useState('')
  const set = (k) => (ev) => setF({ ...f, [k]: ev.target.value, ...(k === 'departmentId' ? { teamId: '' } : {}) })

  const save = async () => {
    setError('')
    if (!f.effectiveDate) { setError('Effective date is required.'); return }
    try {
      const r = await put(`/employees/${emp.id}`, {
        changeType: f.changeType, effectiveDate: f.effectiveDate, fullName: f.fullName, phone: f.phone,
        departmentId: Number(f.departmentId), teamId: f.teamId ? Number(f.teamId) : null, jobRoleId: Number(f.jobRoleId),
        employmentTypeId: Number(f.employmentTypeId), workScheduleId: Number(f.workScheduleId),
        managerId: f.managerId ? Number(f.managerId) : null, clearManager: !f.managerId, extraRoles: f.extraRoles
      })
      onDone(r.changes?.length ? `${r.message} ${r.changes.join('; ')}` : 'No changes were made.')
    } catch (err) { setError(err.message) }
  }

  return (
    <Modal title={`Update ${emp.fullName}`} onClose={onClose}>
      {!opts.data ? <Loading error={opts.error} loading={opts.loading} /> : (() => {
        const o = opts.data
        const dept = o.departments.find((d) => d.id === Number(f.departmentId))
        return (
          <>
            <Alert>{error}</Alert>
            <div className="grid">
              <Field label="Change type" required><select value={f.changeType} onChange={set('changeType')}>{CHANGE_TYPES.map(([v, l]) => <option key={v} value={v}>{l}</option>)}</select></Field>
              <Field label="Effective date" required><input type="date" value={f.effectiveDate} onChange={set('effectiveDate')} /></Field>
              <Field label="Full name"><input value={f.fullName} onChange={set('fullName')} /></Field>
              <Field label="Phone"><input value={f.phone} onChange={set('phone')} /></Field>
              <Field label="Department"><select value={f.departmentId} onChange={set('departmentId')}>{o.departments.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}</select></Field>
              <Field label="Team"><select value={f.teamId} onChange={set('teamId')}><option value="">—</option>{dept?.teams.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}</select></Field>
              <Field label="Job role">
                <select value={f.jobRoleId} onChange={set('jobRoleId')}>
                  {o.jobRoles.filter((j) => j.departmentId === Number(f.departmentId) || j.id === emp.jobRoleId).map((j) => (
                    <option key={j.id} value={j.id} disabled={j.id !== emp.jobRoleId && j.open === 0}>{j.title}{j.id !== emp.jobRoleId && j.open === 0 ? ' (no open position)' : ''}</option>
                  ))}
                </select>
              </Field>
              <Field label="Reporting manager"><select value={f.managerId} onChange={set('managerId')}><option value="">—</option>{o.managers.filter((m) => m.id !== emp.id).map((m) => <option key={m.id} value={m.id}>{m.fullName}</option>)}</select></Field>
              <Field label="Employment type"><select value={f.employmentTypeId} onChange={set('employmentTypeId')}>{o.types.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}</select></Field>
              <Field label="Work schedule"><select value={f.workScheduleId} onChange={set('workScheduleId')}>{o.schedules.map((s) => <option key={s.id} value={s.id}>{s.name} ({hours(s.expectedWeeklyHours)}/wk)</option>)}</select></Field>
            </div>
            <div className="label">System roles</div>
            <div className="row gap wrap" style={{ margin: '6px 0 14px' }}>
              {EXTRA_ROLES.map(([r, label]) => (
                <label key={r} className="row gap"><input type="checkbox" checked={f.extraRoles.includes(r)}
                  onChange={(ev) => setF({ ...f, extraRoles: ev.target.checked ? [...f.extraRoles, r] : f.extraRoles.filter((x) => x !== r) })} />{label}</label>
              ))}
            </div>
            <button className="btn primary" onClick={save}>Save changes</button>
          </>
        )
      })()}
    </Modal>
  )
}

function ExitModal({ emp, onClose, onDone }) {
  const [f, setF] = useState({ exitDate: isoDate(new Date()), reason: '' })
  const [error, setError] = useState('')
  const save = async () => {
    setError('')
    try { const r = await post(`/employees/${emp.id}/exit`, f); onDone(r.message) } catch (err) { setError(err.message) }
  }
  return (
    <Modal title={`Record exit – ${emp.fullName}`} onClose={onClose}>
      <Alert>{error}</Alert>
      <Alert type="warning">The user account is deactivated and the employee is removed from active projects. Past records are kept.</Alert>
      <Field label="Exit date" required><input type="date" value={f.exitDate} onChange={(e) => setF({ ...f, exitDate: e.target.value })} /></Field>
      <Field label="Reason"><textarea value={f.reason} onChange={(e) => setF({ ...f, reason: e.target.value })} /></Field>
      <button className="btn danger" onClick={save}>Confirm exit</button>
    </Modal>
  )
}
