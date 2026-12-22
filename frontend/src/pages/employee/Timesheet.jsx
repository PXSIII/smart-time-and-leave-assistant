
import { useEffect, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import {
  CalendarDays,
  ChevronLeft,
  ChevronRight,
  Clock3,
  Plus,
  Save,
  Send,
  Trash2,
  Check,
  Sparkles,
  BriefcaseBusiness,
  AlertCircle,
  RotateCcw,
  Pencil,
  FileClock
} from 'lucide-react'

import {
  get,
  put,
  post,
  fmtDate,
  isoDate,
  addDays
} from '../../api'

import {
  Alert,
  Loading,
  Status,
  hours
} from '../../components/ui'

let tmpId = 0
const key = () => `n${++tmpId}`

const SOURCE_LABEL = {
  Manual: 'Manual',
  Planned: 'Planned work',
  Calendar: 'Calendar',
  Jira: 'Jira',
  Git: 'Git'
}

function MetricCard({ title, value, icon: Icon, subtitle }) {
  return (
    <div className="card timesheet-metric">
      <div className="row between">
        <span className="muted small">{title}</span>
        <div className="stat-icon">
          <Icon size={19} />
        </div>
      </div>

      <div className="stat">{value}</div>

      <span className="muted small">{subtitle}</span>
    </div>
  )
}

function CompletionRing({ percentage }) {
  const radius = 25
  const circumference = 2 * Math.PI * radius
  const offset = circumference - (percentage / 100) * circumference

  return (
    <div
      className="completion-ring"
      role="img"
      aria-label={`${Math.round(percentage)} percent complete`}
    >
      <svg viewBox="0 0 64 64" aria-hidden="true">
        <circle
          className="completion-ring-track"
          cx="32"
          cy="32"
          r={radius}
          fill="none"
          strokeWidth="5"
        />
        <circle
          className="completion-ring-value"
          cx="32"
          cy="32"
          r={radius}
          fill="none"
          strokeWidth="5"
          strokeLinecap="round"
          strokeDasharray={circumference}
          strokeDashoffset={offset}
          transform="rotate(-90 32 32)"
        />
      </svg>
      <span>{Math.round(percentage)}%</span>
    </div>
  )
}

export default function Timesheet() {
  const [params, setParams] = useSearchParams()

  const week = params.get('week') || isoDate(new Date())

  const [data, setData] = useState(null)
  const [entries, setEntries] = useState([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const [notice, setNotice] = useState({
    type: 'success',
    text: ''
  })

  const [dirty, setDirty] = useState(false)
  const [busy, setBusy] = useState(false)

  // =====================================
  // LOAD AND APPLY TIMESHEET DATA
  // =====================================

  const apply = (view) => {
    setData(view)

    setEntries(
      view.entries.map((e) => ({
        ...e,
        key: key(),
        hours: String(e.hours)
      }))
    )

    setDirty(false)
  }

  useEffect(() => {
    setLoading(true)
    setError('')
    setNotice({ text: '' })

    get(`/timesheets/week?weekStart=${week}`)
      .then(apply)
      .catch((e) => setError(e.message))
      .finally(() => setLoading(false))
  }, [week])

  const editable = data?.canEdit
  const projects = data?.projects || []
  const dayOptions = data?.days || []

  // =====================================
  // LIVE HOURS CALCULATIONS
  // =====================================

  const liveByDay = useMemo(() => {
    const totals = {}

    entries
      .filter((e) => e.isConfirmed)
      .forEach((e) => {
        totals[e.date] =
          (totals[e.date] || 0) +
          (parseFloat(e.hours) || 0)
      })

    return totals
  }, [entries])

  const liveTotal = Object.values(liveByDay)
    .reduce((a, b) => a + b, 0)

  const suggestions = entries.filter(
    (e) => !e.isConfirmed
  )

  const confirmed = entries.filter(
    (e) => e.isConfirmed
  )

  const expectedHours = data?.totals?.expected || 0

  const progress = expectedHours > 0
    ? Math.min(100, (liveTotal / expectedHours) * 100)
    : 0

  const remainingHours = Math.max(
    0,
    expectedHours - liveTotal
  )

  // =====================================
  // ENTRY MANAGEMENT
  // =====================================

  const change = (k, patch) => {
    setEntries((list) =>
      list.map((e) =>
        e.key === k ? { ...e, ...patch } : e
      )
    )

    setDirty(true)
  }

  const remove = (k) => {
    setEntries((list) =>
      list.filter((e) => e.key !== k)
    )

    setDirty(true)
  }

  const addEntry = (source) => {
    if (projects.length === 0) {
      setNotice({
        type: 'warning',
        text: 'You have no projects with active access this week.'
      })

      return
    }

    const firstWorking =
      dayOptions.find((d) => d.expected > 0) ||
      dayOptions[0]

    setEntries((list) => [
      ...list,
      {
        key: key(),
        projectId: projects[0].id,
        taskId: null,
        date: firstWorking.date,
        hours: '',
        description: '',
        source,
        isConfirmed: true
      }
    ])

    setDirty(true)
  }

  const projectTasks = (pid) =>
    projects.find((p) => p.id === Number(pid))?.tasks || []

  // =====================================
  // API PAYLOAD
  // =====================================

  const payload = () => ({
    entries: entries.map((e) => ({
      projectId: Number(e.projectId),
      taskId: e.taskId ? Number(e.taskId) : null,
      date: e.date,
      hours: parseFloat(e.hours),
      description: e.description || null,
      source: e.source,
      isConfirmed: e.isConfirmed
    }))
  })

  // =====================================
  // VALIDATION
  // =====================================

  const validate = () => {
    for (const e of entries) {
      const h = parseFloat(e.hours)

      if (isNaN(h)) {
        return 'Enter the hours for every entry.'
      }

      if (h <= 0) {
        return 'Hours must be greater than 0.'
      }

      if (h > 24) {
        return 'Hours for one entry cannot be more than 24.'
      }
    }

    for (const [d, total] of Object.entries(liveByDay)) {
      if (total > 24) {
        return `Total hours on ${fmtDate(d)} are more than 24.`
      }
    }

    return null
  }

  // =====================================
  // SAVE DRAFT
  // =====================================

  const save = async () => {
    const validation = validate()

    if (validation) {
      setNotice({
        type: 'error',
        text: validation
      })

      return null
    }

    setBusy(true)

    try {
      const view = await put(
        `/timesheets/${data.id}/entries`,
        payload()
      )

      apply(view)

      setNotice({
        type: 'success',
        text: 'Draft saved successfully.'
      })

      return view
    } catch (e) {
      setNotice({
        type: 'error',
        text: e.message
      })

      return null
    } finally {
      setBusy(false)
    }
  }

  // =====================================
  // SUBMIT TIMESHEET
  // =====================================

  const submit = async () => {
    if (suggestions.length > 0) {
      setNotice({
        type: 'error',
        text: 'Review every suggested entry first: confirm, edit or remove it.'
      })

      return
    }

    if (dirty && !(await save())) {
      return
    }

    setBusy(true)

    try {
      const result = await post(
        `/timesheets/${data.id}/submit`
      )

      setNotice({
        type: 'success',
        text: result.message
      })

      apply(
        await get(`/timesheets/week?weekStart=${week}`)
      )
    } catch (e) {
      setNotice({
        type: e.status === 422 ? 'warning' : 'error',
        text: e.message
      })
    } finally {
      setBusy(false)
    }
  }

  // =====================================
  // WEEK NAVIGATION
  // =====================================

  const go = (n) => {
    setParams({
      week: addDays(data?.weekStart || week, n * 7)
    })
  }

  // =====================================
  // ENTRY TABLE ROW
  // =====================================

  const renderRow = (entry, isSuggestion) => (
    <tr
      key={entry.key}
      className={isSuggestion ? 'suggestion' : ''}
    >
      <td>
        <select
          value={entry.date}
          disabled={!editable}
          onChange={(ev) =>
            change(entry.key, {
              date: ev.target.value
            })
          }
          aria-label="Date"
        >
          {dayOptions.map((d) => (
            <option key={d.date} value={d.date}>
              {d.day} {fmtDate(d.date)}
            </option>
          ))}
        </select>
      </td>

      <td>
        <select
          value={entry.projectId}
          disabled={!editable}
          onChange={(ev) =>
            change(entry.key, {
              projectId: ev.target.value,
              taskId: null
            })
          }
          aria-label="Project"
        >
          {projects.map((p) => (
            <option key={p.id} value={p.id}>
              {p.isInternal
                ? p.name
                : `${p.code} ${p.name}`}
            </option>
          ))}

          {!projects.some(
            (p) => p.id === Number(entry.projectId)
          ) && (
            <option value={entry.projectId}>
              {entry.project || 'No access'}
            </option>
          )}
        </select>
      </td>

      <td>
        <select
          value={entry.taskId || ''}
          disabled={!editable}
          onChange={(ev) =>
            change(entry.key, {
              taskId: ev.target.value || null
            })
          }
          aria-label="Task"
        >
          <option value="">No task</option>

          {projectTasks(entry.projectId).map((t) => (
            <option key={t.id} value={t.id}>
              {t.name}
            </option>
          ))}
        </select>
      </td>

      <td style={{ width: 100 }}>
        <input
          type="number"
          min="0.25"
          max="24"
          step="0.25"
          value={entry.hours}
          disabled={!editable}
          onChange={(ev) =>
            change(entry.key, {
              hours: ev.target.value
            })
          }
          aria-label="Hours"
        />
      </td>

      <td>
        <input
          value={entry.description || ''}
          maxLength={500}
          disabled={!editable}
          placeholder="Add a description..."
          onChange={(ev) =>
            change(entry.key, {
              description: ev.target.value
            })
          }
          aria-label="Description"
        />
      </td>

      <td>
        <span className="pill grey">
          {SOURCE_LABEL[entry.source] || entry.source}
        </span>
      </td>

      <td>
        <div className="row gap">
          {editable && isSuggestion && (
            <button
              className="icon-btn"
              title="Confirm entry"
              aria-label="Confirm entry"
              onClick={() =>
                change(entry.key, {
                  isConfirmed: true
                })
              }
            >
              <Check size={17} />
            </button>
          )}

          {editable && (
            <button
              className="icon-btn danger-icon"
              title="Remove entry"
              aria-label="Remove entry"
              onClick={() => remove(entry.key)}
            >
              <Trash2 size={16} />
            </button>
          )}
        </div>
      </td>
    </tr>
  )

  // =====================================
  // CONFIRMED ENTRY CARD
  // =====================================

  const renderEntryCard = (entry) => (
    <article className="timesheet-entry-item" key={entry.key}>
      <div className="timesheet-entry-topline">
        <div className="timesheet-entry-heading">
          <span className="timesheet-entry-date">
            {dayOptions.find((d) => d.date === entry.date)?.day || ''}
            {' · '}
            {fmtDate(entry.date)}
          </span>
          <span className="pill grey">
            {SOURCE_LABEL[entry.source] || entry.source}
          </span>
        </div>

        {editable && (
          <button
            className="icon-btn danger-icon"
            title="Remove entry"
            aria-label="Remove entry"
            onClick={() => remove(entry.key)}
          >
            <Trash2 size={16} />
          </button>
        )}
      </div>

      <div className="timesheet-entry-fields">
        <label className="timesheet-field">
          <span>Project</span>
          <select
            value={entry.projectId}
            disabled={!editable}
            onChange={(ev) =>
              change(entry.key, {
                projectId: ev.target.value,
                taskId: null
              })
            }
            aria-label="Project"
          >
            {projects.map((p) => (
              <option key={p.id} value={p.id}>
                {p.isInternal ? p.name : `${p.code} ${p.name}`}
              </option>
            ))}
            {!projects.some((p) => p.id === Number(entry.projectId)) && (
              <option value={entry.projectId}>
                {entry.project || 'No access'}
              </option>
            )}
          </select>
        </label>

        <label className="timesheet-field">
          <span>Task</span>
          <select
            value={entry.taskId || ''}
            disabled={!editable}
            onChange={(ev) =>
              change(entry.key, {
                taskId: ev.target.value || null
              })
            }
            aria-label="Task"
          >
            <option value="">No task</option>
            {projectTasks(entry.projectId).map((t) => (
              <option key={t.id} value={t.id}>
                {t.name}
              </option>
            ))}
          </select>
        </label>

        <label className="timesheet-field timesheet-hours-field">
          <span>Hours</span>
          <input
            type="number"
            min="0.25"
            max="24"
            step="0.25"
            value={entry.hours}
            disabled={!editable}
            onChange={(ev) =>
              change(entry.key, { hours: ev.target.value })
            }
            aria-label="Hours"
          />
        </label>

        <label className="timesheet-field timesheet-description-field">
          <span>Description</span>
          <input
            value={entry.description || ''}
            maxLength={500}
            disabled={!editable}
            placeholder="What did you work on?"
            onChange={(ev) =>
              change(entry.key, { description: ev.target.value })
            }
            aria-label="Description"
          />
        </label>
      </div>
    </article>
  )

  const tableHead = (
    <thead>
      <tr>
        <th>Date</th>
        <th>Project</th>
        <th>Task</th>
        <th>Hours</th>
        <th>Description</th>
        <th>Source</th>
        <th>Actions</th>
      </tr>
    </thead>
  )

  // =====================================
  // PAGE UI
  // =====================================

  return (
    <div className="page">

      {/* PAGE HEADER */}

      <div className="page-heading row between wrap gap">

        <div>
          <div className="eyebrow">
            MY WORKSPACE / TIMESHEETS
          </div>

          <h1>Weekly timesheet</h1>

          <p className="muted">
            Track, manage and submit your weekly working hours.
          </p>
        </div>

        <div className="week-navigation">

          <button
            className="icon-btn"
            onClick={() => go(-1)}
            title="Previous week"
            aria-label="Previous week"
          >
            <ChevronLeft size={19} />
          </button>

          <button
            className="btn"
            onClick={() => setParams({})}
          >
            <CalendarDays size={15} />
            This week
          </button>

          <button
            className="icon-btn"
            onClick={() => go(1)}
            title="Next week"
            aria-label="Next week"
          >
            <ChevronRight size={19} />
          </button>

        </div>

      </div>

      <Loading error={error} loading={loading} />

      {data && !loading && (
        <>

          {/* NOTIFICATIONS */}

          <Alert
            type={notice.type}
            onClose={() => setNotice({ text: '' })}
          >
            {notice.text}
          </Alert>

          {data.status === 'Rejected' && data.latestDecision && (
            <Alert type="warning">
              Rejected by {data.latestDecision.manager}:
              {' '}“{data.latestDecision.comment}”.
              Correct the timesheet and submit again.
            </Alert>
          )}

          {data.waitingForAccess.length > 0 && (
            <Alert type="info">
              Waiting for IT access approval:
              {' '}{data.waitingForAccess.join(', ')}.
              These projects appear once access is granted.
            </Alert>
          )}

          {/* WEEK SUMMARY */}

          <div className="timesheet-summary-header">

            <div>
              <h2>Week overview</h2>

              <p className="muted small">
                {fmtDate(data.weekStart)} – {fmtDate(data.weekEnd)}
              </p>
            </div>

            <div className="row gap">
              <Status value={data.status} />

              {!editable && (
                <span className="pill grey">
                  Read only
                </span>
              )}
            </div>

          </div>

          <div className="grid timesheet-metrics-grid">

            <MetricCard
              title="Logged hours"
              value={hours(liveTotal)}
              icon={Clock3}
              subtitle="Confirmed entries"
            />

            <MetricCard
              title="Expected hours"
              value={hours(expectedHours)}
              icon={CalendarDays}
              subtitle="Weekly target"
            />

            <MetricCard
              title="Remaining hours"
              value={hours(remainingHours)}
              icon={FileClock}
              subtitle="Hours remaining to target"
            />

            <MetricCard
              title="Suggested entries"
              value={suggestions.length}
              icon={Sparkles}
              subtitle="Awaiting your review"
            />

          </div>

          {/* WEEKLY PROGRESS */}

          <div className="card weekly-progress-card">

            <div className="row between wrap gap">

              <div>
                <h2>Weekly progress</h2>

                <p className="muted small">
                  Your confirmed working hours against the weekly target.
                </p>
              </div>

              <div className="progress-percentage">
                {progress.toFixed(1)}%
              </div>

            </div>

            <div className="progress-track">
              <div
                className="progress-fill"
                style={{
                  width: `${progress}%`
                }}
              />
            </div>

            <div className="row between small muted">
              <span>{hours(liveTotal)} logged</span>
              <span>{hours(expectedHours)} expected</span>
            </div>

          </div>

          {/* DAILY BREAKDOWN */}

          <div className="section-heading">
            <div>
              <h2>Daily breakdown</h2>
              <p className="muted small">
                Your working hours throughout the week.
              </p>
            </div>
          </div>

          <div className="days timesheet-days">
            {data.days.map((d) => {
              const logged = liveByDay[d.date] || 0

              const percentage = d.expected > 0
                ? Math.min(100, (logged / d.expected) * 100)
                : 0

              return (
                <div
                  key={d.date}
                  className={`day timesheet-day ${
                    d.isHoliday
                      ? 'holiday'
                      : !d.isWorkingDay
                        ? 'off'
                        : ''
                  }`}
                >
                  <div className="timesheet-day-top">
                    <div>
                      <span className="strong timesheet-day-name">
                        {d.day}
                      </span>
                      <span className="muted small timesheet-day-date">
                        {fmtDate(d.date)}
                      </span>
                    </div>

                    {d.isHoliday && <AlertCircle size={15} />}
                  </div>

                  <CompletionRing percentage={percentage} />

                  <div className="timesheet-day-hours">
                    <strong>{hours(logged)}</strong>
                    <span className="muted small">
                      of {hours(d.expected)}
                    </span>
                  </div>

                  <div className="timesheet-day-caption">
                    {d.isHoliday
                      ? (d.holidayName || 'Holiday')
                      : !d.isWorkingDay
                        ? 'Non-working day'
                        : `${hours(Math.max(0, d.expected - logged))} remaining`}
                  </div>
                </div>
              )
            })}
          </div>

          {/* SUGGESTED ENTRIES */}

          {suggestions.length > 0 && (
            <div className="card suggested-entries-card">

              <div className="row between wrap gap">

                <div className="row gap">
                  <div className="section-icon suggestion-icon">
                    <Sparkles size={19} />
                  </div>

                  <div>
                    <h2>Suggested entries</h2>

                    <p className="muted small">
                      Review entries generated from your connected tools.
                    </p>
                  </div>
                </div>

                <span className="pill amber">
                  {suggestions.length} awaiting review
                </span>

              </div>

              <div className="suggestion-notice">
                <AlertCircle size={16} />

                <span>
                  Suggested hours are not included in your weekly
                  total until you confirm them.
                </span>
              </div>

              <div className="scroll">
                <table>
                  {tableHead}

                  <tbody>
                    {suggestions.map((e) =>
                      renderRow(e, true)
                    )}
                  </tbody>
                </table>
              </div>

              {editable && (
                <div className="row between wrap gap suggestion-actions">

                  <span className="muted small">
                    Check the entries before confirming.
                  </span>

                  <button
                    className="btn"
                    onClick={() => {
                      setEntries((list) =>
                        list.map((e) => ({
                          ...e,
                          isConfirmed: true
                        }))
                      )

                      setDirty(true)
                    }}
                  >
                    <Check size={15} />
                    Confirm all
                  </button>

                </div>
              )}

            </div>
          )}

          {/* CONFIRMED ENTRIES */}

          <div className="card entries-card">

            <div className="row between wrap gap entries-heading timesheet-entries-heading">

              <div className="row gap">
                <div className="section-icon">
                  <BriefcaseBusiness size={19} />
                </div>

                <div>
                  <h2>Timesheet entries</h2>

                  <p className="muted small">
                    Manage your confirmed project work.
                  </p>
                </div>
              </div>

              {editable && (
                <div className="row gap wrap">

                  <button
                    className="btn"
                    onClick={() => addEntry('Planned')}
                  >
                    <CalendarDays size={15} />
                    Planned work
                  </button>

                  <button
                    className="btn primary"
                    onClick={() => addEntry('Manual')}
                  >
                    <Plus size={16} />
                    Add entry
                  </button>

                </div>
              )}

            </div>

            {confirmed.length === 0 ? (

              <div className="empty-state timesheet-empty-state">

                <div className="empty-state-icon">
                  <Clock3 size={25} />
                </div>

                <h3>No timesheet entries yet</h3>

                <p className="muted small">
                  Start adding your working hours to this week.
                </p>

                {editable && (
                  <button
                    className="btn primary"
                    onClick={() => addEntry('Manual')}
                  >
                    <Plus size={16} />
                    Add your first entry
                  </button>
                )}

              </div>

            ) : (

              <div className="timesheet-entry-list">
                {confirmed.map((entry) => renderEntryCard(entry))}
              </div>

            )}

            {/* FOOTER ACTIONS */}

            {editable && (
              <div className="timesheet-footer">

                <div className="muted small">
                  {dirty ? (
                    <span className="unsaved-label">
                      <AlertCircle size={14} />
                      Unsaved changes
                    </span>
                  ) : (
                    <span>
                      <Check size={14} />
                      All changes saved
                    </span>
                  )}
                </div>

                <div className="row gap wrap">

                  <button
                    className="btn"
                    disabled={busy || !dirty}
                    onClick={save}
                  >
                    <Save size={15} />
                    Save draft
                  </button>

                  <button
                    className="btn primary"
                    disabled={busy}
                    onClick={submit}
                  >
                    <Send size={15} />
                    Submit timesheet
                  </button>

                </div>

              </div>
            )}

          </div>

        </>
      )}

    </div>
  )
}
