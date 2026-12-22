import { useState } from 'react'
import { get, post, put, del, fmtDate } from '../../api'
import { Alert, Field, Loading, Modal, useLoad, hours } from '../../components/ui'

const TABS = [
  ['departments', 'Departments & teams'],
  ['roles', 'Job roles'],
  ['types', 'Employment types'],
  ['schedules', 'Work schedules'],
  ['holidays', 'Holidays']
]

/** PB-02: set up job roles and working hours (HR Admin). */
export default function OrgSetup() {
  const [tab, setTab] = useState('departments')
  const [msg, setMsg] = useState({ type: 'success', text: '' })
  const flash = (text, type = 'success') => setMsg({ type, text })

  return (
    <div className="org-setup-page">
      <div className="org-page-heading">
        <div>
          <h1>Organisation set-up</h1>
          <p className="muted">
            Departments, job roles, employment types, work schedules and holidays
            decide everyone's expected hours.
          </p>
        </div>
      </div>

      <div className="tabs org-tabs">
        {TABS.map(([key, label]) => (
          <button
            key={key}
            className={tab === key ? 'on' : ''}
            onClick={() => {
              setTab(key)
              setMsg({ text: '' })
            }}
          >
            {label}
          </button>
        ))}
      </div>

      <Alert type={msg.type} onClose={() => setMsg({ text: '' })}>
        {msg.text}
      </Alert>

      {tab === 'departments' && <Departments flash={flash} />}
      {tab === 'roles' && <JobRoles flash={flash} />}
      {tab === 'types' && <EmploymentTypes flash={flash} />}
      {tab === 'schedules' && <Schedules flash={flash} />}
      {tab === 'holidays' && <Holidays flash={flash} />}
    </div>
  )
}

/** Small helper: run an API call, show the message, reload. */
const run = async (fn, flash, ok, reload) => {
  try {
    await fn()
    flash(ok)
    reload?.()
    return true
  } catch (e) {
    flash(e.message, 'error')
    return false
  }
}

function Departments({ flash }) {
  const { data, error, loading, reload } = useLoad(
    () => get('/org/departments'),
    []
  )
  const [name, setName] = useState('')
  const [teamName, setTeamName] = useState({})

  return (
    <div className="org-departments">
      {/* Add department */}
      <div className="org-add-department card">
        <div className="org-section-intro">
          <div>
            <h2>Add a department</h2>
            <p className="muted small">
              Create a new department within your organisation.
            </p>
          </div>
        </div>

        <form
          className="org-department-form"
          onSubmit={async (e) => {
            e.preventDefault()

            if (
              await run(
                () => post('/org/departments', { name, isActive: true }),
                flash,
                'Department added.',
                reload
              )
            ) {
              setName('')
            }
          }}
        >
          <input
            placeholder="Enter department name"
            value={name}
            onChange={(e) => setName(e.target.value)}
            required
          />
          <button className="btn primary" type="submit">
            <span>+</span> Add department
          </button>
        </form>
      </div>

      <Loading error={error} loading={loading} />

      {data && (
        <>
          <div className="org-list-heading">
            <div>
              <h2>Departments &amp; teams</h2>
              <p className="muted small">
                Manage your organisation's departments and teams.
              </p>
            </div>
            <span className="muted small">
              {data.length} departments
            </span>
          </div>

          {data.length === 0 ? (
            <div className="card muted">
              No departments have been created yet.
            </div>
          ) : (
            <div className="org-department-grid">
              {data.map((department) => (
                <article
                  key={department.id}
                  className={`org-department-card ${
                    !department.isActive ? 'inactive' : ''
                  }`}
                >
                  <div className="org-department-header">
                    <div className="org-department-title">
                      <h3>{department.name}</h3>
                      {!department.isActive && (
                        <span className="pill grey">Inactive</span>
                      )}
                    </div>

                    <div className="org-department-actions">
                      <button
                        className="btn small"
                        type="button"
                        onClick={() => {
                          const nextName = window.prompt(
                            'Rename department',
                            department.name
                          )

                          if (nextName?.trim()) {
                            run(
                              () =>
                                put(`/org/departments/${department.id}`, {
                                  name: nextName.trim(),
                                  isActive: department.isActive
                                }),
                              flash,
                              'Department updated.',
                              reload
                            )
                          }
                        }}
                      >
                        Rename
                      </button>

                      <button
                        className={`btn small ${
                          department.isActive ? 'danger' : ''
                        }`}
                        type="button"
                        onClick={() =>
                          run(
                            () =>
                              put(`/org/departments/${department.id}`, {
                                name: department.name,
                                isActive: !department.isActive
                              }),
                            flash,
                            department.isActive
                              ? 'Department deactivated.'
                              : 'Department activated.',
                            reload
                          )
                        }
                      >
                        {department.isActive ? 'Deactivate' : 'Activate'}
                      </button>
                    </div>
                  </div>

                  <div className="org-team-section">
                    <div className="org-team-heading">
                      <h4>Teams</h4>
                      <span className="muted small">
                        {department.teams.length} teams
                      </span>
                    </div>

                    <div className="org-team-list">
                      {department.teams.length === 0 ? (
                        <p className="muted small">
                          No teams have been added yet.
                        </p>
                      ) : (
                        department.teams.map((team) => (
                          <button
                            key={team.id}
                            className="org-team-chip"
                            type="button"
                            title="Click to rename team"
                            onClick={() => {
                              const nextName = window.prompt(
                                'Rename team',
                                team.name
                              )

                              if (nextName?.trim()) {
                                run(
                                  () =>
                                    put(`/org/teams/${team.id}`, {
                                      name: nextName.trim()
                                    }),
                                  flash,
                                  'Team updated.',
                                  reload
                                )
                              }
                            }}
                          >
                            {team.name}
                            <span aria-hidden="true">✎</span>
                          </button>
                        ))
                      )}
                    </div>
                  </div>

                  <form
                    className="org-add-team-form"
                    onSubmit={async (e) => {
                      e.preventDefault()

                      if (
                        await run(
                          () =>
                            post(`/org/departments/${department.id}/teams`, {
                              name: teamName[department.id] || ''
                            }),
                          flash,
                          'Team added.',
                          reload
                        )
                      ) {
                        setTeamName((current) => ({
                          ...current,
                          [department.id]: ''
                        }))
                      }
                    }}
                  >
                    <input
                      placeholder="Enter new team name"
                      value={teamName[department.id] || ''}
                      onChange={(e) =>
                        setTeamName((current) => ({
                          ...current,
                          [department.id]: e.target.value
                        }))
                      }
                      required
                    />
                    <button
                      className="btn"
                      type="submit"
                      disabled={!teamName[department.id]?.trim()}
                    >
                      + Add team
                    </button>
                  </form>
                </article>
              ))}
            </div>
          )}
        </>
      )}
    </div>
  )
}

function JobRoles({ flash }) {
  const roles = useLoad(() => get('/org/job-roles'), [])
  const depts = useLoad(() => get('/org/departments'), [])
  const [edit, setEdit] = useState(null)

  const save = async () => {
    const body = {
      title: edit.title,
      departmentId: Number(edit.departmentId),
      approvedHeadcount: Number(edit.approvedHeadcount),
      isActive: edit.isActive
    }

    let warning = null
    const ok = await run(
      async () => {
        const result = edit.id
          ? await put(`/org/job-roles/${edit.id}`, body)
          : await post('/org/job-roles', body)
        warning = result.warning
      },
      flash,
      'Job role saved.',
      roles.reload
    )

    if (ok) {
      setEdit(null)
      if (warning) flash(warning, 'warning')
    }
  }

  return (
    <>
      <div className="row between">
        <span />
        <button
          className="btn primary"
          onClick={() =>
            setEdit({
              title: '',
              departmentId: depts.data?.[0]?.id || '',
              approvedHeadcount: 1,
              isActive: true
            })
          }
        >
          + Add job role
        </button>
      </div>
      <br />

      <Loading error={roles.error} loading={roles.loading} />

      {roles.data && (
        <div className="card scroll">
          <table>
            <thead>
              <tr>
                <th>Job role</th>
                <th>Department</th>
                <th>Approved headcount</th>
                <th>Filled</th>
                <th>Open</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {roles.data.map((job) => (
                <tr key={job.id}>
                  <td>
                    {job.title}{' '}
                    {!job.isActive && <span className="pill grey">Inactive</span>}
                    {job.warning && (
                      <div className="small" style={{ color: 'var(--amber)' }}>
                        {job.warning}
                      </div>
                    )}
                  </td>
                  <td>{job.department}</td>
                  <td>{job.approvedHeadcount}</td>
                  <td>{job.filled}</td>
                  <td>
                    {job.open === 0
                      ? <span className="pill amber">Full</span>
                      : job.open}
                  </td>
                  <td>
                    <button
                      className="btn small"
                      onClick={() => setEdit({ ...job })}
                    >
                      Edit
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {edit && (
        <Modal
          title={edit.id ? 'Edit job role' : 'Add job role'}
          onClose={() => setEdit(null)}
        >
          <Field label="Job role title" required>
            <input
              value={edit.title}
              onChange={(e) => setEdit({ ...edit, title: e.target.value })}
            />
          </Field>

          <Field label="Department" required>
            <select
              value={edit.departmentId}
              onChange={(e) =>
                setEdit({ ...edit, departmentId: e.target.value })
              }
            >
              {depts.data
                ?.filter((department) => department.isActive)
                .map((department) => (
                  <option key={department.id} value={department.id}>
                    {department.name}
                  </option>
                ))}
            </select>
          </Field>

          <Field
            label="Approved headcount"
            hint="How many people the company can hire for this role."
            required
          >
            <input
              type="number"
              min="0"
              value={edit.approvedHeadcount}
              onChange={(e) =>
                setEdit({ ...edit, approvedHeadcount: e.target.value })
              }
            />
          </Field>

          <label className="row gap" style={{ marginBottom: 12 }}>
            <input
              type="checkbox"
              checked={edit.isActive}
              onChange={(e) =>
                setEdit({ ...edit, isActive: e.target.checked })
              }
            />
            Active
          </label>

          <button className="btn primary" onClick={save}>
            Save
          </button>
        </Modal>
      )}
    </>
  )
}

function EmploymentTypes({ flash }) {
  const { data, error, loading, reload } = useLoad(
    () => get('/org/employment-types'),
    []
  )
  const [edit, setEdit] = useState(null)

  const blank = {
    name: '',
    standardHoursPerWeek: 40,
    maxHoursPerDay: 12,
    overtimeAllowed: false,
    overtimeMultiplier: 1.5,
    hasLeaveBalance: true,
    isActive: true
  }

  const save = async () => {
    const body = {
      ...edit,
      standardHoursPerWeek: Number(edit.standardHoursPerWeek),
      maxHoursPerDay: Number(edit.maxHoursPerDay),
      overtimeMultiplier: Number(edit.overtimeMultiplier)
    }

    if (
      await run(
        () =>
          edit.id
            ? put(`/org/employment-types/${edit.id}`, body)
            : post('/org/employment-types', body),
        flash,
        'Employment type saved.',
        reload
      )
    ) {
      setEdit(null)
    }
  }

  return (
    <>
      <div className="row between">
        <span />
        <button className="btn primary" onClick={() => setEdit(blank)}>
          + Add employment type
        </button>
      </div>
      <br />

      <Loading error={error} loading={loading} />

      {data && (
        <div className="card scroll">
          <table>
            <thead>
              <tr>
                <th>Type</th>
                <th>Standard hours / week</th>
                <th>Max hours / day</th>
                <th>Overtime</th>
                <th>Leave balance</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {data.map((type) => (
                <tr key={type.id}>
                  <td>
                    {type.name}{' '}
                    {!type.isActive && <span className="pill grey">Inactive</span>}
                  </td>
                  <td>{hours(type.standardHoursPerWeek)}</td>
                  <td>{hours(type.maxHoursPerDay)}</td>
                  <td>
                    {type.overtimeAllowed
                      ? `Allowed (×${type.overtimeMultiplier})`
                      : 'Not allowed'}
                  </td>
                  <td>{type.hasLeaveBalance ? 'Yes' : 'No'}</td>
                  <td>
                    <button
                      className="btn small"
                      onClick={() => setEdit({ ...type })}
                    >
                      Edit
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {edit && (
        <Modal
          title={edit.id ? 'Edit employment type' : 'Add employment type'}
          onClose={() => setEdit(null)}
        >
          <Field label="Name" required>
            <input
              value={edit.name}
              onChange={(e) => setEdit({ ...edit, name: e.target.value })}
            />
          </Field>

          <div className="grid">
            <Field label="Standard hours / week" required>
              <input
                type="number"
                min="0"
                max="80"
                value={edit.standardHoursPerWeek}
                onChange={(e) =>
                  setEdit({ ...edit, standardHoursPerWeek: e.target.value })
                }
              />
            </Field>
            <Field label="Max hours / day" required>
              <input
                type="number"
                min="1"
                max="24"
                value={edit.maxHoursPerDay}
                onChange={(e) =>
                  setEdit({ ...edit, maxHoursPerDay: e.target.value })
                }
              />
            </Field>
          </div>

          <label className="row gap">
            <input
              type="checkbox"
              checked={edit.overtimeAllowed}
              onChange={(e) =>
                setEdit({ ...edit, overtimeAllowed: e.target.checked })
              }
            />
            Overtime allowed
          </label>

          {edit.overtimeAllowed && (
            <Field label="Overtime multiplier">
              <input
                type="number"
                min="1"
                max="3"
                step="0.25"
                value={edit.overtimeMultiplier}
                onChange={(e) =>
                  setEdit({ ...edit, overtimeMultiplier: e.target.value })
                }
              />
            </Field>
          )}

          <label className="row gap">
            <input
              type="checkbox"
              checked={edit.hasLeaveBalance}
              onChange={(e) =>
                setEdit({ ...edit, hasLeaveBalance: e.target.checked })
              }
            />
            Has a leave balance (used in Sprint 2)
          </label>

          <label className="row gap" style={{ marginBottom: 12 }}>
            <input
              type="checkbox"
              checked={edit.isActive}
              onChange={(e) =>
                setEdit({ ...edit, isActive: e.target.checked })
              }
            />
            Active
          </label>

          <button className="btn primary" onClick={save}>
            Save
          </button>
        </Modal>
      )}
    </>
  )
}

const DAYS = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun']
const toTime = (time) => (time ? time.slice(0, 5) : '')

const calcHours = (schedule) => {
  if (!schedule.startTime || !schedule.endTime) return 0

  const [startHour, startMinute] = schedule.startTime.split(':').map(Number)
  const [endHour, endMinute] = schedule.endTime.split(':').map(Number)

  return Math.max(
    0,
    (
      (endHour * 60 + endMinute) -
      (startHour * 60 + startMinute) -
      Number(schedule.breakMinutes || 0)
    ) / 60
  )
}

function Schedules({ flash }) {
  const { data, error, loading, reload } = useLoad(
    () => get('/org/work-schedules'),
    []
  )
  const [edit, setEdit] = useState(null)

  const blank = {
    name: '',
    workingDays: ['Mon', 'Tue', 'Wed', 'Thu', 'Fri'],
    startTime: '08:30',
    endTime: '17:30',
    breakMinutes: 60,
    isActive: true
  }

  const open = (schedule) =>
    setEdit(
      schedule
        ? {
            ...schedule,
            workingDays: schedule.workingDays.split(','),
            startTime: toTime(schedule.startTime),
            endTime: toTime(schedule.endTime)
          }
        : { ...blank }
    )

  const toggleDay = (day) =>
    setEdit({
      ...edit,
      workingDays: edit.workingDays.includes(day)
        ? edit.workingDays.filter((item) => item !== day)
        : [...edit.workingDays, day]
    })

  const save = async () => {
    const body = {
      ...edit,
      startTime: `${edit.startTime}:00`,
      endTime: `${edit.endTime}:00`,
      breakMinutes: Number(edit.breakMinutes)
    }

    if (
      await run(
        () =>
          edit.id
            ? put(`/org/work-schedules/${edit.id}`, body)
            : post('/org/work-schedules', body),
        flash,
        'Work schedule saved.',
        reload
      )
    ) {
      setEdit(null)
    }
  }

  const perDay = edit ? calcHours(edit) : 0

  return (
    <>
      <div className="row between">
        <span />
        <button className="btn primary" onClick={() => open(null)}>
          + Add work schedule
        </button>
      </div>
      <br />

      <Loading error={error} loading={loading} />

      {data && (
        <div className="card scroll">
          <table>
            <thead>
              <tr>
                <th>Schedule</th>
                <th>Working days</th>
                <th>Hours</th>
                <th>Break</th>
                <th>Per day</th>
                <th>Per week</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {data.map((schedule) => (
                <tr key={schedule.id}>
                  <td>
                    {schedule.name}{' '}
                    {!schedule.isActive && (
                      <span className="pill grey">Inactive</span>
                    )}
                  </td>
                  <td>{schedule.workingDays.replaceAll(',', ', ')}</td>
                  <td>
                    {toTime(schedule.startTime)} – {toTime(schedule.endTime)}
                  </td>
                  <td>{schedule.breakMinutes} min</td>
                  <td>{hours(schedule.hoursPerDay)}</td>
                  <td className="strong">
                    {hours(schedule.expectedWeeklyHours)}
                  </td>
                  <td>
                    <button
                      className="btn small"
                      onClick={() => open(schedule)}
                    >
                      Edit
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {edit && (
        <Modal
          title={edit.id ? 'Edit work schedule' : 'Add work schedule'}
          onClose={() => setEdit(null)}
        >
          <Field label="Schedule name" required>
            <input
              value={edit.name}
              onChange={(e) => setEdit({ ...edit, name: e.target.value })}
            />
          </Field>

          <div className="label">Working days</div>
          <div className="row gap wrap" style={{ margin: '6px 0 12px' }}>
            {DAYS.map((day) => (
              <label key={day} className="row gap">
                <input
                  type="checkbox"
                  checked={edit.workingDays.includes(day)}
                  onChange={() => toggleDay(day)}
                />
                {day}
              </label>
            ))}
          </div>

          <div className="grid">
            <Field label="Start time" required>
              <input
                type="time"
                value={edit.startTime}
                onChange={(e) =>
                  setEdit({ ...edit, startTime: e.target.value })
                }
              />
            </Field>
            <Field label="End time" required>
              <input
                type="time"
                value={edit.endTime}
                onChange={(e) =>
                  setEdit({ ...edit, endTime: e.target.value })
                }
              />
            </Field>
            <Field label="Break (minutes)">
              <input
                type="number"
                min="0"
                max="240"
                value={edit.breakMinutes}
                onChange={(e) =>
                  setEdit({ ...edit, breakMinutes: e.target.value })
                }
              />
            </Field>
          </div>

          <Alert type="info">
            Calculated: {hours(perDay)} per day × {edit.workingDays.length} days
            = {hours(perDay * edit.workingDays.length)} per week
          </Alert>

          <label className="row gap" style={{ marginBottom: 12 }}>
            <input
              type="checkbox"
              checked={edit.isActive}
              onChange={(e) =>
                setEdit({ ...edit, isActive: e.target.checked })
              }
            />
            Active
          </label>

          <button className="btn primary" onClick={save}>
            Save
          </button>
        </Modal>
      )}
    </>
  )
}

function Holidays({ flash }) {
  const [year, setYear] = useState(new Date().getFullYear())
  const { data, error, loading, reload } = useLoad(
    () => get(`/org/holidays?year=${year}`),
    [year]
  )
  const [form, setForm] = useState({
    date: '',
    name: '',
    type: 'Organisational'
  })
  const [note, setNote] = useState('')

  const importYear = async () => {
    try {
      const result = await post('/org/holidays/import', { year })
      flash(
        `${result.added} holidays imported, ${result.skipped} already in the list.`
      )
      setNote(result.note)
      reload()
    } catch (e) {
      flash(e.message, 'error')
    }
  }

  return (
    <>
      <div className="card row between wrap gap">
        <div className="row gap">
          <button className="btn" onClick={() => setYear(year - 1)}>
            ←
          </button>
          <span className="strong">{year}</span>
          <button className="btn" onClick={() => setYear(year + 1)}>
            →
          </button>
        </div>

        <button className="btn primary" onClick={importYear}>
          Import Sri Lankan holidays for {year}
        </button>
      </div>

      <Alert type="warning">{note}</Alert>

      <div className="card">
        <h3>Add a holiday</h3>
        <form
          className="row gap wrap"
          onSubmit={async (e) => {
            e.preventDefault()

            if (
              await run(
                () => post('/org/holidays', form),
                flash,
                'Holiday added.',
                reload
              )
            ) {
              setForm({
                date: '',
                name: '',
                type: 'Organisational'
              })
            }
          }}
        >
          <input
            type="date"
            value={form.date}
            onChange={(e) =>
              setForm({ ...form, date: e.target.value })
            }
            style={{ maxWidth: 170 }}
            required
          />

          <input
            placeholder="Holiday name"
            value={form.name}
            onChange={(e) =>
              setForm({ ...form, name: e.target.value })
            }
            style={{ flex: 1 }}
            required
          />

          <select
            value={form.type}
            onChange={(e) =>
              setForm({ ...form, type: e.target.value })
            }
            style={{ maxWidth: 170 }}
          >
            <option value="Public">Public</option>
            <option value="Poya">Poya</option>
            <option value="Organisational">Organisational</option>
          </select>

          <button className="btn" type="submit">
            Add
          </button>
        </form>
      </div>

      <Loading error={error} loading={loading} />

      {data && (
        <div className="card scroll">
          <table>
            <thead>
              <tr>
                <th>Date</th>
                <th>Name</th>
                <th>Type</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {data.length === 0 && (
                <tr>
                  <td colSpan="4" className="muted">
                    No holidays for {year}.
                  </td>
                </tr>
              )}

              {data.map((holiday) => (
                <tr key={holiday.id}>
                  <td>{fmtDate(holiday.date)}</td>
                  <td>{holiday.name}</td>
                  <td>{holiday.type}</td>
                  <td className="right">
                    <button
                      className="btn small"
                      onClick={() => {
                        const nextName = window.prompt(
                          'Holiday name',
                          holiday.name
                        )

                        if (nextName?.trim()) {
                          run(
                            () =>
                              put(`/org/holidays/${holiday.id}`, {
                                date: holiday.date,
                                name: nextName.trim(),
                                type: holiday.type
                              }),
                            flash,
                            'Holiday updated.',
                            reload
                          )
                        }
                      }}
                    >
                      Rename
                    </button>{' '}
                    <button
                      className="btn small danger"
                      onClick={() => {
                        if (window.confirm(`Delete ${holiday.name}?`)) {
                          run(
                            () => del(`/org/holidays/${holiday.id}`),
                            flash,
                            'Holiday deleted.',
                            reload
                          )
                        }
                      }}
                    >
                      Delete
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  )
}
