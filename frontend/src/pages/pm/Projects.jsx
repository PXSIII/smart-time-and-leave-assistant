import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { get, post, fmtDate } from '../../api'
import { useAuth } from '../../auth'
import { Loading, Modal, Status, useLoad, hours } from '../../components/ui'
import ProjectForm, { emptyProject } from './ProjectForm'

/** PB-04: list of the PM's projects (HR sees all) and Create Project. */
export default function Projects() {
  const { hasRole } = useAuth()
  const navigate = useNavigate()
  const { data, error, loading } = useLoad(() => get('/projects'), [])
  const [creating, setCreating] = useState(false)
  const isPm = hasRole('ProjectManager')

  const create = async (form) => {
    const r = await post('/projects', form)
    navigate(`/projects/${r.id}`)
  }

  return (
    <div>
      <div className="row between">
        <div><h1>{isPm ? 'My projects' : 'All projects'}</h1><p className="muted">Team members can log time on a project only after IT grants access.</p></div>
        {isPm && <button className="btn primary" onClick={() => setCreating(true)}>+ Create project</button>}
      </div>
      <Loading error={error} loading={loading} />
      {data && (
        <div className="card scroll">
          <table>
            <thead><tr><th>Code</th><th>Name</th><th>Client</th><th>Billable</th><th>Dates</th><th>Planned</th><th>Team</th><th>Status</th></tr></thead>
            <tbody>
              {data.length === 0 && <tr><td colSpan="8" className="muted">No projects yet.</td></tr>}
              {data.map((p) => (
                <tr key={p.id}>
                  <td><Link to={`/projects/${p.id}`}>{p.code}</Link></td>
                  <td>{p.name}</td>
                  <td>{p.client || '—'}</td>
                  <td>{p.isBillable ? 'Yes' : 'No'}</td>
                  <td className="small">{fmtDate(p.startDate)} – {p.endDate ? fmtDate(p.endDate) : 'open'}</td>
                  <td>{hours(p.plannedHours)}</td>
                  <td>{p.members} active{p.pending > 0 && <span className="pill amber" style={{ marginLeft: 6 }}>{p.pending} pending</span>}</td>
                  <td><Status value={p.status} /></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {creating && (
        <Modal title="Create project" onClose={() => setCreating(false)}>
          <ProjectForm initial={emptyProject()} submitLabel="Save project" onSubmit={create} onCancel={() => setCreating(false)} />
        </Modal>
      )}
    </div>
  )
}
