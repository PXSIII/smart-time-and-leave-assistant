
import { get } from '../../api'
import {
  Loading,
  Status,
  useLoad,
  hours
} from '../../components/ui'

import {
  Users,
  Clock3,
  CalendarCheck,
  ChartPie,
  Building2,
  ArrowUpRight,
  BriefcaseBusiness,
  Activity
} from 'lucide-react'

function StatCard({ title, value, icon: Icon, description }) {
  return (
    <div className="card overview-stat-card">

      <div className="overview-stat-top">
        <span className="overview-stat-label">
          {title}
        </span>

        <div className="overview-stat-icon">
          <Icon size={19} strokeWidth={1.8} />
        </div>
      </div>

      <div className="overview-stat-value">
        {value}
      </div>

      <div className="overview-stat-description">
        {description}
      </div>

    </div>
  )
}

export default function Overview() {
  const {
    data,
    error,
    loading
  } = useLoad(() => get('/overview'), [])

  const maxHours = Math.max(
    1,
    ...(data?.approvedHoursByDepartment.map(
      d => d.hours
    ) || [1])
  )

  const totalHeadcount =
    data?.headcount.reduce(
      (total, department) => total + department.employees,
      0
    ) || 0

  const totalDepartmentHours =
    data?.approvedHoursByDepartment.reduce(
      (total, department) => total + department.hours,
      0
    ) || 0

  return (
    <div className="page">

      {/* PAGE HEADER */}

      <div className="page-heading">

        <div>
          <div className="eyebrow">
            SURGE GLOBAL / LEADERSHIP
          </div>

          <h1>Overview</h1>

          <p className="page-description">
            Monitor workforce performance, productivity
            and company-wide timesheet activity.
          </p>
        </div>

      </div>

      <Loading
        error={error}
        loading={loading}
      />

      {data && (
        <>

          {/* PERFORMANCE OVERVIEW */}

          <div className="section-heading">

            <div>
              <h2>Performance overview</h2>

              <p className="section-subtitle">
                Approved working hours for {data.month}.
              </p>
            </div>

          </div>

          {/* KPI CARDS */}

          <div className="grid overview-stats">

            <StatCard
              title="Active employees"
              value={totalHeadcount}
              icon={Users}
              description="Total employees across departments"
            />

            <StatCard
              title="Billable hours"
              value={hours(data.billableHours)}
              icon={Clock3}
              description="Approved billable working hours"
            />

            <StatCard
              title="Non-billable hours"
              value={hours(data.nonBillableHours)}
              icon={CalendarCheck}
              description="Approved internal working hours"
            />

            <StatCard
              title="Billable share"
              value={`${data.utilisationPercent}%`}
              icon={ChartPie}
              description="Overall workforce utilisation"
            />

          </div>

          {/* DEPARTMENT ANALYTICS */}

          <div className="section-heading">

            <div>
              <h2>Department analytics</h2>

              <p className="section-subtitle">
                Workforce distribution and approved hours.
              </p>
            </div>

          </div>

          <div className="overview-dashboard-grid">

            {/* APPROVED HOURS */}

            <div className="card overview-panel">

              <div className="overview-panel-header">

                <div>
                  <h2>Approved hours by department</h2>

                  <p className="section-subtitle">
                    Monthly workload distribution.
                  </p>
                </div>

                <div className="overview-panel-icon">
                  <Activity size={19} />
                </div>

              </div>

              {data.approvedHoursByDepartment.length === 0 ? (

                <div className="overview-empty">
                  No approved hours recorded this month yet.
                </div>

              ) : (

                <>

                  {data.approvedHoursByDepartment.map(d => {

                    const percentage =
                      (d.hours / maxHours) * 100

                    return (
                      <div
                        key={d.department}
                        className="department-item"
                      >

                        <div className="department-item-header">

                          <span>
                            {d.department}
                          </span>

                          <strong>
                            {hours(d.hours)}
                          </strong>

                        </div>

                        <div className="progress-track">

                          <div
                            className="progress-fill"
                            style={{
                              width: `${percentage}%`
                            }}
                          />

                        </div>

                      </div>
                    )
                  })}

                  <div className="overview-total-row">
                    <span className="muted small">
                      Total departmental hours
                    </span>

                    <strong>
                      {hours(totalDepartmentHours)}
                    </strong>
                  </div>

                </>
              )}

            </div>

            {/* HEADCOUNT */}

            <div className="card overview-panel">

              <div className="overview-panel-header">

                <div>
                  <h2>Headcount distribution</h2>

                  <p className="section-subtitle">
                    Employees across departments.
                  </p>
                </div>

                <div className="overview-panel-icon">
                  <Building2 size={19} />
                </div>

              </div>

              {data.headcount.length === 0 ? (

                <div className="overview-empty">
                  No department information available.
                </div>

              ) : (

                <div className="headcount-list">

                  {data.headcount.map(d => (

                    <div
                      key={d.department}
                      className="headcount-item"
                    >

                      <div>
                        <div className="headcount-name">
                          {d.department}
                        </div>

                        <div className="headcount-description">
                          Department employees
                        </div>
                      </div>

                      <div className="headcount-count">
                        {d.employees}
                      </div>

                    </div>

                  ))}

                </div>

              )}

            </div>

          </div>

          {/* WEEKLY TIMESHEET STATUS */}

          <div className="section-heading">

            <div>
              <h2>Weekly timesheet activity</h2>

              <p className="section-subtitle">
                Current workforce submission overview.
              </p>
            </div>

          </div>

          <div className="card overview-panel overview-status-panel">

            <div className="overview-panel-header">

              <div>
                <h2>This week's timesheets</h2>

                <p className="section-subtitle">
                  Overview of employee timesheet statuses.
                </p>
              </div>

              <div className="overview-panel-icon">
                <BriefcaseBusiness size={19} />
              </div>

            </div>

            {data.thisWeekTimesheets.length === 0 ? (

              <div className="overview-empty">
                No timesheets have been started this week.
              </div>

            ) : (

              <div className="overview-status-grid">

                {data.thisWeekTimesheets.map(s => (

                  <div
                    key={s.status}
                    className="overview-status-item"
                  >

                    <Status value={s.status} />

                    <span className="overview-status-count">
                      {s.count}
                    </span>

                  </div>

                ))}

              </div>

            )}

          </div>

        </>
      )}

    </div>
  )
}
