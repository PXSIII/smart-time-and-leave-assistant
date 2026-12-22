import { useNavigate } from 'react-router-dom'
import { get, post, fmtDateTime } from '../api'
import { Loading, useLoad } from '../components/ui'

export default function Notifications() {
  const navigate = useNavigate()
  const { data, error, loading, reload } = useLoad(() => get('/notifications'), [])

  const open = async (n) => {
    if (!n.isRead) await post(`/notifications/${n.id}/read`)
    if (n.link) navigate(n.link)
    else reload()
  }

  return (
    <div>
      <div className="row between"><h1>Notifications</h1>
        <button className="btn" onClick={async () => { await post('/notifications/read-all'); reload() }}>Mark all as read</button>
      </div>
      <Loading error={error} loading={loading && !data} />
      {data && (
        <div className="card">
          {data.items.length === 0 && <p className="muted">No notifications yet.</p>}
          {data.items.map((n) => (
            <div key={n.id} className="row between" style={{ padding: '10px 0', borderBottom: '1px solid var(--line)' }}>
              <div>
                <div className={n.isRead ? '' : 'strong'}>{n.message}</div>
                <div className="muted small">{fmtDateTime(n.createdAt)}</div>
              </div>
              <button className="btn small" onClick={() => open(n)}>{n.link ? 'Open' : 'Mark read'}</button>
            </div>
          ))}
        </div>
      )}
    </div>
  )
}
