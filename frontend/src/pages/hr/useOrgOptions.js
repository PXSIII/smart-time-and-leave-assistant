import { get } from '../../api'
import { useLoad } from '../../components/ui'

/** Dropdown data for the employee forms: only active items are offered. */
export function useOrgOptions() {
  return useLoad(async () => {
    const [departments, jobRoles, types, schedules, managers] = await Promise.all([
      get('/org/departments'), get('/org/job-roles'), get('/org/employment-types'), get('/org/work-schedules'), get('/employees/managers')
    ])
    return {
      departments: departments.filter((d) => d.isActive),
      jobRoles: jobRoles.filter((j) => j.isActive),
      types: types.filter((t) => t.isActive),
      schedules: schedules.filter((s) => s.isActive),
      managers
    }
  }, [])
}

/** Extra system roles HR can give on top of "Employee". */
export const EXTRA_ROLES = [
  ['Manager', 'Manager (approves timesheets)'],
  ['ProjectManager', 'Project Manager'],
  ['HRAdmin', 'HR Admin'],
  ['ITAdmin', 'IT Admin (grants project access)'],
  ['Leadership', 'Leadership']
]
