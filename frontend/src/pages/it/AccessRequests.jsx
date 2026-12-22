import { useState } from 'react'
import { get, post, fmtDate, fmtDateTime } from '../../api'
import { Alert, Field, Loading, Modal, Status, useLoad } from '../../components/ui'

/** PB-04 (IT Admin): grant or reject project access requested by Project Managers. */
export default function AccessRequests() {
  const [tab, setTab] = useState('pending')
  const { data, error, loading, reload } = useLoad(() => get(`/access-requests?status=${tab}`), [tab])
  const [msg, setMsg] = useState({ type: 'success', text: '' })
  const [rejecting, setRejecting] = useState(null)
  const [reason, setReason] = useState('')

  const grant = async (r) => {
    try { const res = await post(`/access-requests/${r.id}/grant`); setMsg({ type: 'success', text: res.message }); reload() }
    catch (e) { setMsg({ type: 'error', text: e.message }); reload() }
  }
  const reject = async () => {
    if (!reason.trim()) { setMsg({ type: 'error', text: 'A reason is required to reject access.' }); return }
    try {
      const res = await post(`/access-requests/${rejecting.id}/reject`, { reason })
      setMsg({ type: 'success', text: res.message }); setRejecting(null); setReason(''); reload()
    } catch (e) { setMsg({ type: 'error', text: e.message }) }
  }

  return (
    <div>
      <h1>Project access requests</h1>
      <p className="muted">When a Project Manager assigns someone to a project, IT grants access before the project appears in their timesheet.</p>
      <div className="tabs">{[['pending', 'Pending'], ['history', 'History']].map(([k, l]) => <button key={k} className={tab === k ? 'on' : ''} onClick={() => setTab(k)}>{l}</button>)}</div>
      <Alert type={msg.type} onClose={() => setMsg({ text: '' })}>{msg.text}</Alert>
      <Loading error={error} loading={loading} />
      {data && (
        <div className="card scroll">
          <table>
            <thead><tr><th>Employee</th><th>Project</th><th>Allocation</th><th>Dates</th><th>Requested by</th><th>{tab === 'pending' ? 'Requested' : 'Decision'}</th><th></th></tr></thead>
            <tbody>
              {data.length === 0 && <tr><td colSpan="7" className="muted">{tab === 'pending' ? 'No pending requests.' : 'No decisions yet.'}</td></tr>}
              {data.map((r) => (
                <tr key={r.id}>
                  <td>{r.employee} <span className="muted small">{r.employeeCode}</span>{r.employeeStatus !== 'Active' && <div><Status value={r.employeeStatus} /></div>}</td>
                  <td>{r.projectCode} {r.project}</td>
                  <td>{r.allocationPercent}%</td>
                  <td className="small">{fmtDate(r.startDate)} – {fmtDate(r.endDate)}</td>
                  <td>{r.requestedBy || '—'}</td>
                  <td className="small">
                    {tab === 'pending' ? fmtDateTime(r.requestedAt) : <>
                      <Status value={r.accessStatus} /> {r.reviewedBy && <>by {r.reviewedBy}</>} {fmtDateTime(r.reviewedAt)}
                      {r.rejectionReason && <div className="muted">“{r.rejectionReason}”</div>}
                    </>}
                  </td>
                  <td className="right" style={{ whiteSpace: 'nowrap' }}>
                    {tab === 'pending' && <>
                      <button className="btn small primary" onClick={() => grant(r)}>Grant</button>{' '}
                      <button className="btn small danger" onClick={() => { setRejecting(r); setReason('') }}>Reject</button>
                    </>}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {rejecting && (
        <Modal title={`Reject access – ${rejecting.employee}`} onClose={() => setRejecting(null)}>
          <p className="muted">{rejecting.projectCode} {rejecting.project}. The Project Manager will see this reason.</p>
          <Field label="Reason" required><textarea value={reason} maxLength={500} onChange={(e) => setReason(e.target.value)} /></Field>
          <button className="btn danger" onClick={reject}>Reject access</button>
        </Modal>
      )}
    </div>
  )
}
