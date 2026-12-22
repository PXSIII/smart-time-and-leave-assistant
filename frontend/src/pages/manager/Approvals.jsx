import { useState } from 'react'
import { Link } from 'react-router-dom'
import { get, fmtDate, fmtDateTime } from '../../api'
import { Loading, Status, useLoad, hours } from '../../components/ui'

/** PB-06: pending timesheets for the manager's own team only. */
export default function Approvals() {
  const [tab, setTab] = useState('pending')
  const pending = useLoad(() => get('/approvals/pending'), [])
  const history = useLoad(() => get('/approvals/history'), [])
  const team = useLoad(() => get('/approvals/team'), [])

  return (
    <div>
      <h1>Timesheet approvals</h1>
      <div className="tabs">
        {[['pending', `Pending${pending.data ? ` (${pending.data.length})` : ''}`], ['history', 'My decisions'], ['team', 'My team']].map(([k, l]) => (
          <button key={k} className={tab === k ? 'on' : ''} onClick={() => setTab(k)}>{l}</button>
        ))}
      </div>

      {tab === 'pending' && (
        <>
          <Loading error={pending.error} loading={pending.loading} />
          {pending.data && (pending.data.length === 0 ? (
            <div className="card"><p className="muted">No pending timesheets.</p></div>
          ) : (
            <div className="card scroll">
              <table>
                <thead><tr><th>Employee</th><th>Week of</th><th>Logged</th><th>Expected</th><th>Difference</th><th>Submitted</th><th></th></tr></thead>
                <tbody>
                  {pending.data.map((t) => (
                    <tr key={t.id}>
                      <td>{t.employee} <span className="muted small">{t.employeeCode}</span></td>
                      <td>{fmtDate(t.weekStart)}</td>
                      <td>{hours(t.logged)}</td>
                      <td>{hours(t.expected)}</td>
                      <td className={t.difference < 0 ? 'strong' : ''}>{t.difference > 0 ? '+' : ''}{hours(t.difference)}</td>
                      <td>{fmtDateTime(t.submittedAt)}</td>
                      <td><Link className="btn small primary" to={`/approvals/${t.id}`}>Review</Link></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ))}
        </>
      )}

      {tab === 'history' && (
        <>
          <Loading error={history.error} loading={history.loading} />
          {history.data && (
            <div className="card scroll">
              <table>
                <thead><tr><th>Employee</th><th>Week of</th><th>Hours</th><th>Decision</th><th>Comment</th><th>Decided</th></tr></thead>
                <tbody>
                  {history.data.length === 0 && <tr><td colSpan="6" className="muted">No decisions yet.</td></tr>}
                  {history.data.map((h, i) => (
                    <tr key={i}>
                      <td>{h.employee}</td><td>{fmtDate(h.weekStart)}</td><td>{hours(h.totalHours)}</td>
                      <td><Status value={h.decision} /></td><td>{h.comment || <span className="muted">—</span>}</td><td>{fmtDateTime(h.decidedAt)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </>
      )}

      {tab === 'team' && (
        <>
          <Loading error={team.error} loading={team.loading} />
          {team.data && (
            <div className="card scroll">
              <table>
                <thead><tr><th>Name</th><th>ID</th><th>Job role</th><th>Department</th></tr></thead>
                <tbody>
                  {team.data.length === 0 && <tr><td colSpan="4" className="muted">No team members.</td></tr>}
                  {team.data.map((e) => <tr key={e.id}><td>{e.fullName}</td><td>{e.employeeCode}</td><td>{e.jobRole}</td><td>{e.department}</td></tr>)}
                </tbody>
              </table>
            </div>
          )}
        </>
      )}
    </div>
  )
}
