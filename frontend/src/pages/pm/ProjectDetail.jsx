import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { get, post, put, del, fmtDate, fmtDateTime } from '../../api'
import { Alert, Field, Loading, Modal, Status, useLoad, hours } from '../../components/ui'
import ProjectForm from './ProjectForm'

/** PB-04: project details, tasks with planned hours, assign staff (→ IT access request), team status, approved hours. */
export default function ProjectDetail() {
  const { id } = useParams()
  const { data: p, error, loading, reload } = useLoad(() => get(`/projects/${id}`), [id])
  const memberHours = useLoad(() => get(`/projects/${id}/hours`), [id])
  const [msg, setMsg] = useState({ type: 'success', text: '' })
  const [editing, setEditing] = useState(false)
  const [assigning, setAssigning] = useState(null) // null | {} (new) | assignment row (edit)
  const [task, setTask] = useState({ name: '', plannedHours: '' })

  const flash = (text, type = 'success') => setMsg({ type, text })

  const saveProject = async (form) => {
    const r = await put(`/projects/${id}`, form)
    setEditing(false); flash(r.message); reload()
  }

  const addTask = async (e) => {
    e.preventDefault()
    try {
      await post(`/projects/${id}/tasks`, { name: task.name, plannedHours: parseFloat(task.plannedHours) || 0 })
      setTask({ name: '', plannedHours: '' }); flash('Task added.'); reload()
    } catch (err) { flash(err.message, 'error') }
  }

  const remove = async (a) => {
    if (!window.confirm(`Remove ${a.employee} from this project? Their past time entries are kept.`)) return
    try { const r = await del(`/projects/${id}/assignments/${a.id}`); flash(r.message); reload() } catch (err) { flash(err.message, 'error') }
  }

  if (!p) return <div><p><Link to="/projects">← Projects</Link></p><Loading error={error} loading={loading} /></div>

  return (
    <div>
      <p><Link to="/projects">← Projects</Link></p>
      <div className="row between wrap gap">
        <div>
          <h1>{p.code} · {p.name}</h1>
          <div className="muted">{p.client || 'Internal'} · {p.isBillable ? 'Billable' : 'Non-billable'} · {fmtDate(p.startDate)} – {p.endDate ? fmtDate(p.endDate) : 'open'}</div>
        </div>
        <div className="row gap"><Status value={p.status} />{p.canEdit && <button className="btn" onClick={() => setEditing(true)}>Edit project</button>}</div>
      </div>
      <br />
      <Alert type={msg.type} onClose={() => setMsg({ text: '' })}>{msg.text}</Alert>
      {p.description && <div className="card"><p style={{ margin: 0 }}>{p.description}</p></div>}

      <div className="grid">
        <div className="card"><div className="muted small">Planned hours</div><div className="stat">{hours(p.plannedHours)}</div></div>
        <div className="card"><div className="muted small">Approved hours logged</div><div className="stat">{hours(p.approvedHours)}</div></div>
        <div className="card"><div className="muted small">Team</div><div className="stat">{p.team.filter((t) => t.accessStatus === 'Active').length}</div>
          <div className="muted small">{p.team.filter((t) => t.accessStatus === 'PendingAccess').length} waiting for IT</div></div>
      </div>

      <div className="card">
        <div className="row between"><h2>Team members</h2>{p.canEdit && <button className="btn primary" onClick={() => setAssigning({})}>+ Assign staff</button>}</div>
        <div className="scroll">
          <table>
            <thead><tr><th>Employee</th><th>Job role</th><th>Allocation</th><th>Dates</th><th>Access</th><th></th></tr></thead>
            <tbody>
              {p.team.length === 0 && <tr><td colSpan="6" className="muted">No one assigned yet.</td></tr>}
              {p.team.map((a) => (
                <tr key={a.id}>
                  <td>{a.employee}</td><td>{a.jobRole}</td><td>{a.allocationPercent}%</td>
                  <td className="small">{fmtDate(a.startDate)} – {fmtDate(a.endDate)}</td>
                  <td>
                    <Status value={a.accessStatus} />
                    {a.accessStatus === 'Rejected' && <div className="small" style={{ color: 'var(--red)' }}>IT: {a.rejectionReason}</div>}
                    {a.accessStatus === 'PendingAccess' && <div className="small muted">Requested {fmtDateTime(a.requestedAt)}</div>}
                  </td>
                  <td className="right" style={{ whiteSpace: 'nowrap' }}>
                    {p.canEdit && <>
                      <button className="btn small" onClick={() => setAssigning(a)}>{a.accessStatus === 'Rejected' ? 'Edit & resubmit' : 'Edit'}</button>{' '}
                      <button className="btn small danger" onClick={() => remove(a)}>Remove</button>
                    </>}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      <div className="grid">
        <div className="card">
          <h2>Tasks</h2>
          <TaskList tasks={p.tasks} canEdit={p.canEdit} projectId={id} onChange={reload} onError={(t) => flash(t, 'error')} />
          {p.canEdit && (
            <form className="row gap wrap" onSubmit={addTask} style={{ marginTop: 10 }}>
              <input placeholder="Task name" value={task.name} onChange={(e) => setTask({ ...task, name: e.target.value })} style={{ flex: 2 }} />
              <input type="number" min="0.5" step="0.5" placeholder="Planned h" value={task.plannedHours} onChange={(e) => setTask({ ...task, plannedHours: e.target.value })} style={{ flex: 1 }} />
              <button className="btn">Add task</button>
            </form>
          )}
        </div>
        <div className="card">
          <h2>Approved hours by member</h2>
          {memberHours.data?.length === 0 && <p className="muted">No approved hours yet.</p>}
          {memberHours.data?.map((m) => <div key={m.employeeId} className="row between"><span>{m.employee}</span><span className="strong">{hours(m.approvedHours)}</span></div>)}
        </div>
      </div>

      {editing && (
        <Modal title="Edit project" onClose={() => setEditing(false)}>
          <ProjectForm initial={p} submitLabel="Save changes" onSubmit={saveProject} onCancel={() => setEditing(false)} />
        </Modal>
      )}
      {assigning && (
        <AssignModal project={p} assignment={assigning.id ? assigning : null}
          onClose={() => setAssigning(null)}
          onDone={(text) => { setAssigning(null); flash(text); reload() }} />
      )}
    </div>
  )
}

function TaskList({ tasks, canEdit, projectId, onChange, onError }) {
  const [edit, setEdit] = useState(null)
  if (tasks.length === 0) return <p className="muted">No tasks yet.</p>
  const save = async () => {
    try { await put(`/projects/${projectId}/tasks/${edit.id}`, { name: edit.name, plannedHours: parseFloat(edit.plannedHours) || 0 }); setEdit(null); onChange() }
    catch (e) { onError(e.message) }
  }
  return tasks.map((t) => edit?.id === t.id ? (
    <div key={t.id} className="row gap" style={{ marginBottom: 6 }}>
      <input value={edit.name} onChange={(e) => setEdit({ ...edit, name: e.target.value })} style={{ flex: 2 }} />
      <input type="number" value={edit.plannedHours} onChange={(e) => setEdit({ ...edit, plannedHours: e.target.value })} style={{ flex: 1 }} />
      <button className="btn small primary" onClick={save}>Save</button><button className="btn small" onClick={() => setEdit(null)}>Cancel</button>
    </div>
  ) : (
    <div key={t.id} className="row between" style={{ padding: '4px 0' }}>
      <span>{t.name}</span>
      <span className="row gap"><span className="strong">{hours(t.plannedHours)}</span>{canEdit && <button className="link small" onClick={() => setEdit({ ...t })}>Edit</button>}</span>
    </div>
  ))
}

function AssignModal({ project, assignment, onClose, onDone }) {
  const [q, setQ] = useState('')
  const [results, setResults] = useState(null)
  const [emp, setEmp] = useState(assignment ? { id: assignment.employeeId, fullName: assignment.employee } : null)
  const [f, setF] = useState({
    allocationPercent: assignment?.allocationPercent ?? 50,
    startDate: assignment?.startDate ?? project.startDate,
    endDate: assignment?.endDate ?? project.endDate ?? ''
  })
  const [error, setError] = useState('')
  const [overWarning, setOverWarning] = useState(null)

  const search = async (e) => {
    e.preventDefault()
    try { setResults(await get(`/projects/employee-search?q=${encodeURIComponent(q)}`)) } catch (err) { setError(err.message) }
  }

  const save = async (confirm = false) => {
    setError('')
    if (!emp) { setError('Select an employee.'); return }
    if (!f.startDate || !f.endDate) { setError('Assignment start and end dates are required.'); return }
    const body = { employeeId: emp.id, allocationPercent: Number(f.allocationPercent), startDate: f.startDate, endDate: f.endDate, confirmOverAllocation: confirm }
    try {
      const r = assignment
        ? await put(`/projects/${project.id}/assignments/${assignment.id}`, body)
        : await post(`/projects/${project.id}/assignments`, body)
      onDone(r.message)
    } catch (err) {
      if (err.status === 409 && err.details?.overAllocation) setOverWarning(err.message)
      else setError(err.message)
    }
  }

  return (
    <Modal title={assignment ? `Edit assignment – ${assignment.employee}` : 'Assign staff'} onClose={onClose}>
      <Alert>{error}</Alert>
      {!assignment && (
        <>
          <form className="row gap" onSubmit={search}>
            <input placeholder="Search by name, ID or email" value={q} onChange={(e) => setQ(e.target.value)} />
            <button className="btn">Search</button>
          </form>
          {results && (
            <div style={{ maxHeight: 200, overflow: 'auto', margin: '10px 0' }}>
              {results.length === 0 && <p className="muted">No employee found.</p>}
              {results.map((r) => (
                <label key={r.id} className="row between" style={{ padding: '6px 0', borderBottom: '1px solid var(--line)', cursor: 'pointer' }}>
                  <span className="row gap"><input type="radio" name="emp" checked={emp?.id === r.id} onChange={() => setEmp(r)} />
                    <span>{r.fullName} <span className="muted small">{r.employeeCode} · {r.jobRole}</span></span></span>
                  <span className={`pill ${r.currentAllocation >= 100 ? 'red' : r.currentAllocation >= 70 ? 'amber' : 'green'}`}>{r.currentAllocation}% allocated</span>
                </label>
              ))}
            </div>
          )}
        </>
      )}
      {emp && <p>Selected: <strong>{emp.fullName}</strong></p>}
      <div className="grid">
        <Field label="Allocation %" required><input type="number" min="1" max="100" value={f.allocationPercent} onChange={(e) => setF({ ...f, allocationPercent: e.target.value })} /></Field>
        <Field label="Start date" required><input type="date" value={f.startDate} onChange={(e) => setF({ ...f, startDate: e.target.value })} /></Field>
        <Field label="End date" required><input type="date" value={f.endDate} onChange={(e) => setF({ ...f, endDate: e.target.value })} /></Field>
      </div>
      <p className="muted small">After saving, the request goes to IT. The employee can log time once IT grants access.</p>
      {overWarning ? (
        <Alert type="warning">
          <span>{overWarning} Continue anyway?</span>{' '}
          <button className="btn small" onClick={() => save(true)}>Yes, assign</button>{' '}
          <button className="btn small" onClick={() => setOverWarning(null)}>Change</button>
        </Alert>
      ) : (
        <div className="row gap"><button className="btn primary" onClick={() => save(false)}>{assignment?.accessStatus === 'Rejected' ? 'Resubmit to IT' : 'Save assignment'}</button><button className="btn" onClick={onClose}>Cancel</button></div>
      )}
    </Modal>
  )
}
