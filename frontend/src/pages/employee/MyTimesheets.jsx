import { Link } from 'react-router-dom'
import { get, fmtDate, fmtDateTime } from '../../api'
import { Loading, Status, useLoad, hours } from '../../components/ui'

export default function MyTimesheets() {
  const { data, error, loading } = useLoad(() => get('/timesheets/mine'), [])
  return (
    <div>
      <h1>My timesheets</h1>
      <p className="muted">Status of every week you have opened or submitted.</p>
      <Loading error={error} loading={loading} />
      {data && (
        <div className="card scroll">
          <table>
            <thead><tr><th>Week of</th><th>Status</th><th>Hours</th><th>Submitted</th><th>Manager comment</th><th></th></tr></thead>
            <tbody>
              {data.length === 0 && <tr><td colSpan="6" className="muted">No timesheets yet.</td></tr>}
              {data.map((t) => (
                <tr key={t.id}>
                  <td>{fmtDate(t.weekStart)}</td>
                  <td><Status value={t.status} /></td>
                  <td>{hours(t.logged)}</td>
                  <td>{fmtDateTime(t.submittedAt)}</td>
                  <td>{t.lastComment || <span className="muted">—</span>}</td>
                  <td><Link to={`/timesheet?week=${t.weekStart}`}>Open</Link></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  )
}
