import { currentSeminarian, currentSeminaryId, currentStaff, hasGroup, isAdmin, seminarianName, staffName } from '../access'
import { ACADEMIC_YEAR, TODAY } from '../clock'
import { db } from '../db'
import { evaluationStateOf, openPetitionOf, runningPlacementOf } from '../derive'
import { PPF_STAGES, type FormationStage, type Seminarian, type TaskType } from '../model'
import { ok, refuse } from '../respond'

export interface DashboardCard {
  key: string
  label: string
  value: number
  hint: string
  to: string
  tone: 'primary' | 'info' | 'warning' | 'danger'
}

export interface DashboardTask {
  id: number
  task: string
  seminarian: string
  type: TaskType
  dueDate: string
  status: 'Open' | 'In Progress'
  overdue: boolean
  to: string
}

export interface DashboardChartPoint {
  name: string
  value: number
}

/** The Dashboard of the signed-in staff member: what it counts depends on the role (Admin the whole seminary, Formator the assigned men, Faculty the own courses). */
export interface DashboardAnswer {
  scope: string
  stageCards: DashboardCard[]
  workCards: DashboardCard[]
  chart: DashboardChartPoint[]
  tasks: DashboardTask[]
  banner: string | null
}

/** The greeting of a seminarian's My Home. */
export interface MyHomeAnswer {
  name: string
  stage: FormationStage
  yearLevel: string
  formator: string
  sponsor: string
  seminary: string
}

const inFormation = (person: Seminarian) => person.status === 'Active' || person.status === 'On Leave'

export const dashboardApi = {
  myHome: () => {
    const person = currentSeminarian()
    if (!person) return refuse(403, 'My Home Is For Seminarians.')
    const formator = db.staff.find((member) => member.id === person.formatorId)
    return ok<MyHomeAnswer>({
      name: seminarianName(person), stage: person.stage, yearLevel: person.yearLevel, formator: formator ? staffName(formator) : '-',
      sponsor: db.sponsors.find((sponsor) => sponsor.id === person.sponsorId)?.name ?? '-', seminary: db.seminaries.find((seminary) => seminary.id === person.seminaryId)?.name ?? '-',
    })
  },

  get: () => {
    const staff = currentStaff()
    if (!staff) return refuse(403, 'The Dashboard Is For Staff.')
    const seminaryId = currentSeminaryId()
    const admin = isAdmin(staff)
    const formator = staff.roles.includes('Formator')
    const facultyOnly = !admin && !formator
    const all = db.seminarians.filter((person) => person.seminaryId === seminaryId && inFormation(person))
    const mine = admin || facultyOnly ? all : all.filter((person) => person.formatorId === staff.id)

    const minor: FormationStage[] = mine.some((person) => person.stage === 'Minor Seminary Pathway') ? ['Minor Seminary Pathway'] : []
    const stageCards: DashboardCard[] = facultyOnly ? [] : [...PPF_STAGES, ...minor].map((stage) => ({
      key: stage, label: stage, value: mine.filter((person) => person.stage === stage).length, hint: stage === 'Minor Seminary Pathway' ? 'Pathway, not a stage' : 'Seminarians in this stage', to: '/seminarians', tone: 'primary',
    }))

    const openSemesters = new Set(db.semesters.filter((semester) => semester.seminaryId === seminaryId && semester.status !== 'Locked').map((semester) => semester.id))
    const courses = db.offerings.filter((course) => course.facultyId === staff.id && openSemesters.has(course.semesterId) && course.enrollments.length > 0)
    const facultyCards: DashboardCard[] = staff.roles.includes('Faculty') ? [
      { key: 'courses', label: 'My Courses', value: courses.length, hint: courses.map((course) => course.code).join(', ') || 'No course this semester', to: '/academics', tone: 'info' },
      { key: 'grades', label: 'Grades Pending', value: courses.reduce((sum, course) => sum + course.enrollments.filter((item) => item.grade === null).length, 0), hint: 'Grades still to enter', to: '/academics', tone: 'warning' },
    ] : []
    const formationCards: DashboardCard[] = facultyOnly ? [
      { key: 'review', label: 'In Faculty Review', value: all.filter((person) => evaluationStateOf(person.id) === 'Faculty Review').length, hint: 'Evaluations open for votes', to: '/evaluations', tone: 'primary' },
    ] : [
      { key: 'due', label: 'Evaluations Due', value: mine.filter((person) => person.status === 'Active' && ['Not Opened', 'Draft', 'Sent Back'].includes(evaluationStateOf(person.id))).length, hint: `Cycle ${ACADEMIC_YEAR}`, to: '/evaluations', tone: 'warning' },
      { key: 'release', label: 'Awaiting Release', value: mine.filter((person) => ['Admin Signed', 'Seminarian Read'].includes(evaluationStateOf(person.id))).length, hint: 'Signed, not yet released', to: '/evaluations', tone: 'info' },
      { key: 'internships', label: 'Internships Running', value: mine.filter((person) => runningPlacementOf(person.id) !== undefined).length, hint: 'Placements this term', to: '/internships', tone: 'primary' },
    ]
    const workCards: DashboardCard[] = [
      ...facultyCards,
      ...formationCards,
      { key: 'petitions', label: 'Petitions Pending', value: mine.filter((person) => { const petition = openPetitionOf(person.id); return petition !== undefined && petition.status !== 'Called' }).length, hint: 'Milestone petitions open', to: '/milestones', tone: 'danger' },
    ]

    const levels = db.settings[seminaryId]?.yearLevels ?? []
    const chart = levels
      .map((level) => ({ name: level.name, value: mine.filter((person) => person.yearLevel === level.name || (level.stage === 'Minor Seminary Pathway' && person.stage === 'Minor Seminary Pathway')).length }))
      .filter((point) => point.value > 0)

    const tasks = db.tasks
      .filter((task) => task.seminaryId === seminaryId && task.staffIds.includes(staff.id) && (!task.formationDecision || hasGroup(staff, 'Formation Decisions')))
      .map((task): DashboardTask => {
        const person = db.seminarians.find((item) => item.id === task.seminarianId)
        return { id: task.id, task: task.task, seminarian: person ? seminarianName(person) : '-', type: task.type, dueDate: task.dueDate, status: task.status, overdue: task.dueDate < TODAY, to: task.to }
      })
      .sort((a, b) => Number(b.overdue) - Number(a.overdue) || a.dueDate.localeCompare(b.dueDate))

    const missing = mine.filter((person) => person.status === 'Active' && evaluationStateOf(person.id) === 'Not Opened')
    const banner = facultyOnly || missing.length === 0 ? null
      : `${String(missing.length)} active seminarian${missing.length === 1 ? ' has' : 's have'} no released evaluation for ${ACADEMIC_YEAR} after the spring due date: ${missing.map(seminarianName).join(', ')}.`

    const scope = admin ? 'Whole Seminary' : facultyOnly ? 'My Courses And Votes' : 'My Assigned Seminarians'
    return ok<DashboardAnswer>({ scope, stageCards, workCards, chart, tasks, banner })
  },
}
