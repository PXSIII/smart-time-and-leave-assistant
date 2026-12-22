import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { get, post, fmtDate, fmtDateTime } from '../../api'
import { Alert, Field, Loading, Status, useLoad, hours } from '../../components/ui'

/** PB-06: review details, compare logged vs expected hours, approve (optional comment) or reject (comment required). */
export default function ApprovalDetail() {
  const { id } = useParams()
  const { data, error, loading, reload } = useLoad(() => get(`/approvals/${id}`), [id])
  const [comment, setComment] = useState('')
  const [msg, setMsg] = useState({ type: 'success', text: '' })
  const [busy, setBusy] = useState(false)

  const decide = async (action) => {
    if (action === 'reject' && !comment.trim()) { setMsg({ type: 'error', text: 'Comment is required when rejecting a timesheet.' }); return }
    setBusy(true)
    try {
      const r = await post(`/approvals/${id}/${action}`, { comment })
      setMsg({ type: 'success', text: r.message })
      setComment('')
      reload()
    } catch (e) { setMsg({ type: 'error', text: e.message }) } finally { setBusy(false) }
  }

  return (
    <div>
      <p><Link to="/approvals">← Back to approvals</Link></p>
      <Loading error={error} loading={loading && !data} />
      {data && (
        <>
          <div className="row between wrap gap">
            <div>
              <h1>{data.employee.fullName}</h1>
              <div className="muted">{data.employee.employeeCode} · Week of {fmtDate(data.weekStart)} · Submitted {fmtDateTime(data.submittedAt)}</div>
            </div>
            <Status value={data.status} />
          </div>
          <br />
          <Alert type={msg.type} onClose={() => setMsg({ text: '' })}>{msg.text}</Alert>

          <div className="card">
            <h2>Logged vs expected hours</h2>
            <div className="scroll">
              <table>
                <thead><tr><th>Day</th><th>Expected</th><th>Logged</th><th>Difference</th></tr></thead>
                <tbody>
                  {data.days.map((d) => (
                    <tr key={d.date}>
                      <td>{d.day} {fmtDate(d.date)} {d.holidayName && <span className="muted small">({d.holidayName})</span>}</td>
                      <td>{hours(d.expected)}</td><td>{hours(d.logged)}</td>
                      <td className={d.difference !== 0 ? 'strong' : 'muted'}>{d.difference > 0 ? '+' : ''}{hours(d.difference)}</td>
                    </tr>
                  ))}
                  <tr className="strong">
                    <td>Week total</td><td>{hours(data.totals.expected)}</td><td>{hours(data.totals.logged)}</td>
                    <td>{data.totals.difference > 0 ? '+' : ''}{hours(data.totals.difference)}</td>
                  </tr>
                </tbody>
              </table>
            </div>
          </div>

          <div className="grid">
            <div className="card">
              <h2>Hours by project</h2>
              {data.byProject.map((p) => <div key={p.project} className="row between"><span>{p.project}</span><span className="strong">{hours(p.hours)}</span></div>)}
            </div>
            <div className="card">
              <h2>Previous decisions</h2>
              {data.decisions.length === 0 ? <p className="muted">None.</p> : data.decisions.map((d, i) => (
                <div key={i} className="small"><Status value={d.decision} /> {d.manager}, {fmtDateTime(d.decidedAt)}{d.comment && <>: “{d.comment}”</>}</div>
              ))}
            </div>
          </div>

          <div className="card scroll">
            <h2>Entries</h2>
            <table>
              <thead><tr><th>Date</th><th>Project</th><th>Hours</th><th>Description</th><th>Source</th></tr></thead>
              <tbody>
                {data.entries.map((e) => (
                  <tr key={e.id}><td>{fmtDate(e.date)}</td><td>{e.project}</td><td>{hours(e.hours)}</td><td>{e.description || '—'}</td><td className="muted small">{e.source}</td></tr>
                ))}
              </tbody>
            </table>
          </div>

          {data.status === 'Submitted' ? (
            <div className="card">
              <h2>Decision</h2>
              <Field label="Comment" hint="Optional when approving. Required when rejecting.">
                <textarea value={comment} maxLength={500} onChange={(e) => setComment(e.target.value)} />
              </Field>
              <div className="row gap">
                <button className="btn primary" disabled={busy} onClick={() => decide('approve')}>Approve</button>
                <button className="btn danger" disabled={busy} onClick={() => decide('reject')}>Reject</button>
              </div>
            </div>
          ) : (
            <Alert type="info">This timesheet has been {data.status.toLowerCase()} and is no longer waiting for a decision.</Alert>
          )}
        </>
      )}
    </div>
  )
}
