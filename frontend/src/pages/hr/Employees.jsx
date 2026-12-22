import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Pencil } from 'lucide-react'
import { get } from '../../api'
import { Loading, Status, useLoad } from '../../components/ui'

/** PB-03: search and view employee records. */
function getInitials(name = '') {
  return name
    .split(' ')
    .filter(Boolean)
    .slice(0, 2)
    .map((word) => word[0])
    .join('')
    .toUpperCase()
}

export default function Employees() {
  const [q, setQ] = useState('')
  const [query, setQuery] = useState('')
  const [includeExited, setIncludeExited] = useState(false)

  const { data, error, loading } = useLoad(
    () => get(`/employees?q=${encodeURIComponent(query)}&includeExited=${includeExited}`),
    [query, includeExited]
  )

  return (
    <div className="employees-page">
      <div className="row between wrap gap employee-heading">
        <div>
          <h1>Employees</h1>
          <p className="muted">Manage and view your organisation's employees.</p>
        </div>
        <Link
          className="add-employee-btn"
          to="/hr/employees/new"
        >
          <span>+</span>
          Add Employee
        </Link>
      </div>

      <form
        className="card row gap wrap employee-search"
        onSubmit={(e) => {
          e.preventDefault()
          setQuery(q)
        }}
      >
        <input
          placeholder="Search by name, employee ID, email or department"
          value={q}
          onChange={(e) => setQ(e.target.value)}
          style={{ flex: 1 }}
        />
        <button className="btn">Search</button>
        <label className="row gap small employee-checkbox">
          <input
            type="checkbox"
            checked={includeExited}
            onChange={(e) => setIncludeExited(e.target.checked)}
          />
          Include exited
        </label>
      </form>

      <Loading error={error} loading={loading} />

      {data && (
        <>
          <div className="employee-results-heading">
            <h2>Team Members</h2>
            <span className="muted small">{data.length} employees found</span>
          </div>

          {data.length === 0 ? (
            <div className="card muted">No employees found.</div>
          ) : (
            <div className="employee-card-grid">
              {data.map((employee) => (
                <article className="employee-profile-card" key={employee.id}>
                  <Link
                    to={`/hr/employees/${employee.id}`}
                    className="employee-edit-btn"
                    title={`Edit ${employee.fullName}`}
                    aria-label={`Edit ${employee.fullName}`}
                  >
                    <Pencil size={16} />
                  </Link>

                  <div className="employee-avatar">
                    {getInitials(employee.fullName)}
                  </div>

                  <div className="employee-profile-info">
                    <Link
                      to={`/hr/employees/${employee.id}`}
                      className="employee-profile-name"
                    >
                      {employee.fullName}
                    </Link>
                    <p className="employee-job-role">{employee.jobRole}</p>
                    <span className={`employee-type ${
                      employee.employmentType?.toLowerCase().replace(/\s+/g, '-')
                    }`}>
                      {employee.employmentType}
                    </span>
                  </div>

                  <div className="employee-card-details">
                    <div className="employee-detail-item">
                      <span>Employee ID</span>
                      <strong>{employee.employeeCode}</strong>
                    </div>
                    <div className="employee-detail-item">
                      <span>Department</span>
                      <strong>{employee.department}</strong>
                    </div>
                    <div className="employee-detail-item">
                      <span>Email</span>
                      <strong className="employee-email">{employee.email}</strong>
                    </div>
                    <div className="employee-detail-item">
                      <span>Manager</span>
                      <strong>{employee.manager || '—'}</strong>
                    </div>
                  </div>

                  <div className="employee-card-footer">
                    <span className="muted small">Employment status</span>
                    <Status value={employee.status} />
                  </div>
                </article>
              ))}
            </div>
          )}
        </>
      )}
    </div>
  )
}
