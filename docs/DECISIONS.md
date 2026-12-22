# Requirements check and build decisions – Sprint 1

This file compares `Smart_Time_and_Leave_Assistant_Sprint_1_Requirements.docx` with the team's product backlog, the UML diagrams, and the lecturer's feedback. Where they disagree, it records the choice the code makes. **Please update the requirements document to match**, so that the document, the diagrams and the product all say the same thing.

## 1. Conflicts and how the code resolves them

| # | Requirements document says | Backlog / diagrams / lecturer say | Built as | Why |
|---|---|---|---|---|
| 1 | Assigning a member to a project gives them access straight away | Lecturer: the IT department grants project access | PM assigns → status **Pending access** → IT Admin **grants** or **rejects with a reason** → only then does the project show in the employee's timesheet | This follows the lecturer's instruction and the updated PB-04 diagrams |
| 2 | Notifications are Sprint 2 | The PB-04/05/06 diagrams send notifications | Simple in-app notifications are in Sprint 1. Email and Slack/Teams stay in Sprint 2 | The Sprint 1 diagrams already show these messages |
| 3 | Time entries use a start and end time | PB-05: hours per project per day | Hours (0.25–24, max 2 decimals) per project per day, with an optional task and description | Matches the backlog and diagrams, and is simpler to compare with expected hours |
| 4 | Status "Pending Approval" | Diagrams: "Submitted" | **Draft → Submitted → Approved / Rejected** (Rejected → edit → Submitted again) | Matches the diagrams and test cases |
| 5 | HR emails the login details (password) | – | HR creates the employee → the system emails a **one-time activation link (valid 72 h)** → the employee sets their own password | A password is never sent by email, which is safer and also covers "first login" |
| 6b | Timesheets are about project work | Surge brief: *each person's* timesheet | **Everyone logs time.** Real projects still need PM assignment + IT access; a built-in **"Internal / non-project work"** item (tasks: Meetings, Training, Administration, Support) is open to every employee with no assignment. Leadership at the top (no reporting manager) gets their timesheet **approved automatically** on submit; anyone else without a manager must contact HR | Matches "each person's timesheet", keeps payroll and utilisation complete, and gives HR, IT and Leadership something to log against |
| 6 | One role per user | Leadership is also a manager; a PM can also be an employee | A user can hold **several roles** (UserRoles table). Everyone gets *Employee*; HR adds others | Real people have more than one role |

## 2. In the diagrams/backlog but missing from the requirements document (now built – add to the document)

- **PB-02:** approved headcount per job role (filled / open count, warning when headcount drops below current staff); overtime rules and max hours per day per employment type; expected hours calculated from start/end time minus break; Sri Lankan holiday import (Poya days calculated); deactivate a department only when it has no active employees.
- **PB-03:** "No open position" check when adding or changing a job role; change type + **effective date** for every update; change history; exit is blocked while the person still manages active staff; on exit the account is deactivated and project access removed.
- **PB-04:** project client, billable flag, status and description; tasks with planned hours; employee search showing **current allocation %**; **over-allocation warning** (above 100 %) that the PM can confirm; assignment dates must sit inside the project dates; resubmit a rejected request; remove a member (past entries are kept); approved hours per member.
- **PB-05:** suggested entries from connected tools that the employee must confirm, edit or remove; **missing-hours warning** blocks submit; extra hours are blocked unless the employment type allows overtime; a day can't go over 24 h or the employment type's max hours per day; holidays and non-working days expect 0 h; the employee chooses which tools are connected.
- **PB-06:** logged vs expected hours per day; comment **optional to approve, required to reject**; managers only see their own team's timesheets and only confirmed entries.
- **PB-01:** last login time and a login record; all sessions end on logout, password reset, role change or exit.

## 3. Kept from the requirements document (not in the diagrams)

Employee ID and phone number, project description and status, the Leadership overview page, and "Remember me" left out on purpose (sessions last 60 minutes).

## 4. Requirement → code traceability

| Requirement | Backend | Frontend |
|---|---|---|
| PB-01 Login / logout / reset / activate | `AuthController`, `TokenService`, `PasswordService`, session check in `Program.cs` | `Login`, `ForgotPassword`, `ResetPassword`, `auth.jsx` |
| PB-02 Org set-up | `OrganisationController`, `WorkTimeService`, `HolidayCalendar` | `hr/OrgSetup.jsx` |
| PB-03 Employee records | `EmployeesController` | `hr/Employees`, `hr/EmployeeNew`, `hr/EmployeeDetail` |
| PB-04 Projects and assignments | `ProjectsController` | `pm/Projects`, `pm/ProjectDetail` |
| PB-04 IT grants access | `AccessRequestsController` | `it/AccessRequests` |
| PB-05 Weekly timesheet | `TimesheetsController`, `WorkTimeService.WeekAsync` | `employee/Timesheet`, `employee/MyTimesheets`, `employee/Tools` |
| PB-06 Approve / reject | `ApprovalsController` | `manager/Approvals`, `manager/ApprovalDetail` |
| Notifications | `NotificationService`, `NotificationsController` | `Notifications`, bell in `Layout` |
| Leadership view | `OverviewController` | `leadership/Overview` |
| Role-based access | `[Authorize(Roles = …)]` on every controller | `Protected` route guard in `App.jsx`, role menu in `Layout` |

## 5. Security notes

- Passwords are hashed with BCrypt and must have 8+ characters with an uppercase letter, a lowercase letter and a number.
- Reset and activation tokens are random, stored only as SHA-256 hashes, used once, and expire (reset 30 min, activation 72 h).
- Login and forgot-password give the same message whether or not the email exists.
- Every API endpoint checks the role on the server; the frontend checks are only for the menu.
- Managers can open only timesheets submitted to them; PMs only their own projects.
