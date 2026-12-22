import { useState } from 'react'
import { get, put } from '../../api'
import { Alert, Loading, useLoad } from '../../components/ui'

/** The employee decides which work tools are used to suggest timesheet entries (privacy). */
export default function Tools() {
  const { data, error, loading, setData } = useLoad(() => get('/timesheets/tools'), [])
  const [msg, setMsg] = useState('')
  const [err, setErr] = useState('')

  const toggle = async (field) => {
    setMsg(''); setErr('')
    const next = { ...data, [field]: !data[field] }
    try {
      const r = await put('/timesheets/tools', next)
      setData({ calendarConnected: r.calendarConnected, jiraConnected: r.jiraConnected, gitConnected: r.gitConnected })
      setMsg(r.message)
    } catch (e) { setErr(e.message) }
  }

  const tools = [
    ['calendarConnected', 'Calendar', 'Meetings become suggested entries for the project they belong to.'],
    ['jiraConnected', 'Jira', 'Time on Jira tasks becomes suggested entries.'],
    ['gitConnected', 'Git', 'Commit activity becomes suggested entries.'],
  ]

  return (
    <div>
      <h1>Connected tools</h1>
      <p className="muted">Choose which tools can suggest entries for your timesheet. Raw activity is only visible to you; your manager only sees the entries you confirm.</p>
      <Alert type="info">Sprint 1 uses a demonstration integration: suggestions come from sample activity data, not live Calendar, Jira or Git accounts.</Alert>
      <Alert type="success">{msg}</Alert>
      <Alert>{err}</Alert>
      <Loading error={error} loading={loading} />
      {data && tools.map(([field, name, desc]) => (
        <div key={field} className="card row between">
          <div><div className="strong">{name}</div><div className="muted small">{desc}</div></div>
          <label className="row gap">
            <input type="checkbox" checked={!!data[field]} onChange={() => toggle(field)} />
            {data[field] ? 'Connected' : 'Not connected'}
          </label>
        </div>
      ))}
    </div>
  )
}
