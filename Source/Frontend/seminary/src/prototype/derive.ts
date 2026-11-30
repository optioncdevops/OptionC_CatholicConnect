import { currentUserName, isAdmin } from './access'
import { TODAY, ageOn, nowStamp } from './clock'
import { db, nextId } from './db'
import type {
  EvaluationRecord, EvaluationState, MilestoneName, NotificationType, Petition, Placement, Semester, Seminarian, SeminarianRecord, Sponsor, StaffMember,
} from './model'
import { MILESTONES } from './model'
import { recordFor } from './seedPhases'

/**
 * Rules shared by several areas of the prototype's Seminary API (one place, so every page agrees): a seminarian's record, his current evaluation, his
 * completed courses and credits, time in stage, the canonical checks of a milestone, scope and spiritual-director exclusion, notifications and history.
 */

//#region Lookups
export const seminarianById = (id: number): Seminarian | undefined => db.seminarians.find((person) => person.id === id)
export const staffById = (id: number | null | undefined): StaffMember | undefined => db.staff.find((member) => member.id === id)
export const sponsorOf = (person: Pick<Seminarian, 'sponsorId'>): Sponsor | undefined => db.sponsors.find((sponsor) => sponsor.id === person.sponsorId)
export const staffNameOf = (id: number | null | undefined): string => {
  const member = staffById(id)
  return member ? [member.title, member.firstName, member.lastName].filter(Boolean).join(' ') : '-'
}
export const seminarianNameOf = (id: number): string => {
  const person = seminarianById(id)
  return person ? [person.title, person.firstName, person.lastName].filter(Boolean).join(' ') : '-'
}

/** The record of a seminarian (created with the defaults when a new one has none yet, for example right after Accept). */
export function recordOf(seminarianId: number): SeminarianRecord | undefined {
  const person = seminarianById(seminarianId)
  if (!person) return undefined
  db.records[seminarianId] ??= recordFor(person, TODAY)
  return db.records[seminarianId]
}

/** True when the religious seminarian is a professed member of a clerical institute (candidacy is not required, canon 1034). */
export const isProfessedReligious = (person: Seminarian): boolean => sponsorOf(person)?.type === 'Religious' && (person.religiousStage ?? '').includes('Vows')

/** Adds an entry to the seminarian's History tab. */
export function addHistory(seminarianId: number, text: string): void {
  recordOf(seminarianId)?.history.push({ at: nowStamp(), by: currentUserName(), text })
}

/** Writes a notification (the bell and the Notifications page): for the staff of the seminary, or for one account (`seminarian-1`). */
export function pushNotification(seminaryId: number, type: NotificationType, text: string, to: string, accountKey: string | null = null): void {
  db.notifications.unshift({ id: nextId(db.notifications), seminaryId, type, text, at: nowStamp(), read: false, to, accountKey })
}

/** `yyyy-MM-dd` moved by whole months (the end of a shorter month is clamped). */
export function addMonths(iso: string, months: number): string {
  const [year = 0, month = 1, day = 1] = iso.split('-').map((part) => Number.parseInt(part, 10))
  const total = year * 12 + (month - 1) + months
  const targetYear = Math.floor(total / 12)
  const targetMonth = (total % 12) + 1
  const lastDay = new Date(Date.UTC(targetYear, targetMonth, 0)).getUTCDate()
  return `${String(targetYear)}-${String(targetMonth).padStart(2, '0')}-${String(Math.min(day, lastDay)).padStart(2, '0')}`
}

/** Whole days from `from` to `to` (`yyyy-MM-dd`). */
export const daysBetween = (from: string, to: string): number => Math.round((Date.parse(`${to}T00:00:00Z`) - Date.parse(`${from}T00:00:00Z`)) / 86400000)
//#endregion

//#region Scope
/**
 * What a staff member may see of a seminarian: an Admin everything; a Formator his own assigned men in full (and the Faculty summary of the others when he
 * also teaches); Faculty a read-only summary of everyone; nobody else anything.
 */
export function scopeOf(staff: StaffMember | undefined, person: Seminarian): 'full' | 'summary' | null {
  if (!staff || !staff.seminaryIds.includes(person.seminaryId)) return null
  if (isAdmin(staff)) return 'full'
  if (staff.roles.includes('Formator') && person.formatorId === staff.id) return 'full'
  if (staff.roles.includes('Faculty')) return 'summary'
  return null
}

/** True when the staff member is recorded as the seminarian's spiritual director (excluded from his evaluations and votes). */
export const isSpiritualDirectorOf = (staffId: number | undefined, seminarianId: number): boolean =>
  staffId !== undefined && seminarianById(seminarianId)?.spiritualDirectorStaffId === staffId
//#endregion

//#region Evaluations
/** The latest evaluation cycle of the seminary. */
export const currentCycle = (seminaryId: number) => db.cycles.filter((cycle) => cycle.seminaryId === seminaryId).sort((a, b) => b.openedOn.localeCompare(a.openedOn))[0]

/** The seminarian's evaluation in the current cycle (the highest version), if the cycle includes him. */
export function currentEvaluation(seminarianId: number): EvaluationRecord | undefined {
  const person = seminarianById(seminarianId)
  const cycle = person ? currentCycle(person.seminaryId) : undefined
  return db.evaluations.filter((evaluation) => evaluation.seminarianId === seminarianId && evaluation.cycleId === cycle?.id).sort((a, b) => b.version - a.version)[0]
}

/** The status of the seminarian's current evaluation, or "Not Opened" when the current cycle does not include him. */
export const evaluationStateOf = (seminarianId: number): EvaluationState => currentEvaluation(seminarianId)?.status ?? 'Not Opened'

/** His latest released (or acknowledged) evaluation. */
export const latestReleased = (seminarianId: number): EvaluationRecord | undefined =>
  db.evaluations.filter((evaluation) => evaluation.seminarianId === seminarianId && (evaluation.status === 'Released' || evaluation.status === 'Acknowledged'))
    .sort((a, b) => (b.releasedOn ?? '').localeCompare(a.releasedOn ?? '') || b.version - a.version)[0]

/** The recommendation of his latest released evaluation (Formation shows it; Propose Next Stage needs "Advance" or "Advance With Conditions"). */
export const lastRecommendation = (seminarianId: number): string | null => latestReleased(seminarianId)?.recommendation ?? null
//#endregion

//#region Academics
export interface CompletedCourse {
  offeringId: number
  code: string
  title: string
  area: string
  credits: number
  grade: string
  year: string
  term: string
  semesterId: number
  faculty: string
}

const semesterOf = (id: number): Semester | undefined => db.semesters.find((semester) => semester.id === id)

/** The grades of the seminary's scale that count as passed. */
export const passingGrades = (seminaryId: number): Set<string> => new Set((db.settings[seminaryId]?.gradeScale ?? []).filter((grade) => grade.passing).map((grade) => grade.grade))

/** The courses he completed: a passing grade in a locked semester (the transcript; there is no GPA). */
export function completedCourses(seminarianId: number): CompletedCourse[] {
  const person = seminarianById(seminarianId)
  if (!person) return []
  const passing = passingGrades(person.seminaryId)
  return db.offerings.flatMap((offering) => {
    const semester = semesterOf(offering.semesterId)
    const enrollment = offering.enrollments.find((item) => item.seminarianId === seminarianId)
    if (!semester || semester.status !== 'Locked' || !enrollment?.grade || !passing.has(enrollment.grade)) return []
    return [{ offeringId: offering.id, code: offering.code, title: offering.title, area: offering.area, credits: offering.credits, grade: enrollment.grade, year: semester.year, term: semester.term, semesterId: semester.id, faculty: staffNameOf(offering.facultyId) }]
  }).sort((a, b) => a.semesterId - b.semesterId || a.code.localeCompare(b.code))
}

/** Credit hours: earned before the seminary plus completed here, by area. */
export function creditsOf(seminarianId: number): { philosophy: number; theology: number; total: number } {
  const prior = recordOf(seminarianId)?.priorCredits ?? { philosophy: 0, theology: 0 }
  const courses = completedCourses(seminarianId)
  const sum = (area: string) => courses.filter((course) => course.area === area).reduce((total, course) => total + course.credits, 0)
  return { philosophy: prior.philosophy + sum('Philosophy'), theology: prior.theology + sum('Theology'), total: prior.philosophy + prior.theology + courses.reduce((total, course) => total + course.credits, 0) }
}

export interface PrerequisiteStatus {
  philosophy: { have: number; need: number; ok: boolean }
  theology: { have: number; need: number; ok: boolean }
  ok: boolean
}

/** The theology prerequisites of Settings against his credits (needed to move from Discipleship to Configuration). */
export function prerequisitesOf(seminarianId: number): PrerequisiteStatus {
  const person = seminarianById(seminarianId)
  const need = db.settings[person?.seminaryId ?? 0]?.prerequisites ?? { philosophyCredits: 30, theologyCredits: 12 }
  const credits = creditsOf(seminarianId)
  const philosophy = { have: credits.philosophy, need: need.philosophyCredits, ok: credits.philosophy >= need.philosophyCredits }
  const theology = { have: credits.theology, need: need.theologyCredits, ok: credits.theology >= need.theologyCredits }
  return { philosophy, theology, ok: philosophy.ok && theology.ok }
}
//#endregion

//#region Formation
/** Days in the current stage: from its start to today (or its end), without the days of leave (a leave still running pauses the count). */
export function daysInStage(seminarianId: number): number {
  const record = recordOf(seminarianId)
  const current = record?.stageHistory.at(-1)
  if (!record || !current) return 0
  const leaveDays = record.leave && record.leave.start >= current.start ? Math.max(0, daysBetween(record.leave.start, TODAY)) : 0
  return Math.max(0, daysBetween(current.start, current.end ?? TODAY) - current.pausedDays - leaveDays)
}

/** "1 Yr 2 Mo", "3 Mo" or "12 Days". */
export function durationText(days: number): string {
  const years = Math.floor(days / 365)
  const months = Math.floor((days % 365) / 30)
  if (years === 0 && months === 0) return `${String(days)} Days`
  return [years > 0 ? `${String(years)} Yr` : '', months > 0 ? `${String(months)} Mo` : ''].filter(Boolean).join(' ')
}

export const pendingProposalOf = (seminarianId: number) => db.proposals.find((proposal) => proposal.seminarianId === seminarianId && proposal.status === 'Pending')
//#endregion

//#region Internships And Milestones
export const runningPlacementOf = (seminarianId: number): Placement | undefined => db.placements.find((placement) => placement.seminarianId === seminarianId && placement.status === 'Running')

/** His open petition (not yet decided and received, deferred or refused). */
export const openPetitionOf = (seminarianId: number): Petition | undefined =>
  db.petitions.find((petition) => petition.seminarianId === seminarianId && ['Petitioned', 'Voting', 'Sent To Sponsor', 'Called'].includes(petition.status))

export type CheckState = 'pass' | 'fail' | 'na'

export interface MilestoneCheck {
  key: string
  label: string
  state: CheckState
  detail: string
  canon: string
}

const check = (key: string, label: string, ok: boolean, detail: string, canon = ''): MilestoneCheck => ({ key, label, state: ok ? 'pass' : 'fail', detail, canon })

/**
 * The canonical checks of a petition, measured on its planned date: candidacy after admission and before the diaconate (canon 1034; not required for a
 * professed religious), the ministries before the diaconate with six months after Acolyte (canon 1035), the ages (canon 1031), the declaration of freedom,
 * documents, scrutiny and retreat (canons 1036, 1050, 1051, 1039), the promise of celibacy or perpetual vows (canon 1037), six months after the diaconate.
 */
export function milestoneChecks(petition: Petition): MilestoneCheck[] {
  const person = seminarianById(petition.seminarianId)
  const record = recordOf(petition.seminarianId)
  if (!person || !record) return []
  const received = record.milestones
  const religious = sponsorOf(person)?.type === 'Religious'
  const professed = isProfessedReligious(person)
  const age = ageOn(person.dateOfBirth, petition.plannedDate)
  const checks: MilestoneCheck[] = []
  const candidacy = professed
    ? { key: 'candidacy', label: 'Candidacy', state: 'na' as const, detail: 'Not applicable - professed religious.', canon: 'Canon 1034' }
    : check('candidacy', 'Candidacy Received', received.Candidacy !== null, received.Candidacy ? `Received ${received.Candidacy}.` : 'Not yet received.', 'Canon 1034')
  if (petition.milestone === 'Candidacy') {
    checks.push(professed ? candidacy : check('admitted', 'Admitted To The Seminary', person.status === 'Active', 'Candidacy comes after admission.', 'Canon 1034'))
  }
  if (petition.milestone === 'Lector') checks.push(candidacy)
  if (petition.milestone === 'Acolyte') checks.push(check('lector', 'Lector Received', received.Lector !== null, received.Lector ? `Received ${received.Lector}.` : 'Not yet received.', 'Canon 1035 §1'))
  if (petition.milestone === 'Diaconate') {
    checks.push(candidacy)
    checks.push(check('ministries', 'Lector And Acolyte Received', received.Lector !== null && received.Acolyte !== null, 'Both ministries before the diaconate.', 'Canon 1035 §1'))
    checks.push(check('acolyteInterval', 'Six Months After Acolyte', received.Acolyte !== null && addMonths(received.Acolyte, 6) <= petition.plannedDate, received.Acolyte ? `Acolyte ${received.Acolyte}; planned ${petition.plannedDate}.` : 'Acolyte not received.', 'Canon 1035 §2'))
    checks.push(check('age23', 'At Least 23 Years Old', age >= 23, `${String(age)} on ${petition.plannedDate}.`, 'Canon 1031'))
    checks.push(religious
      ? check('vows', 'Perpetual Vows Recorded', record.perpetualVows !== null, record.perpetualVows ? `Perpetual vows ${record.perpetualVows}.` : 'Perpetual vows are not recorded yet.', 'Canon 1037')
      : check('celibacy', 'Promise Of Celibacy', petition.documents.find((item) => item.key === 'celibacy')?.received ?? false, 'The promise is made before the diaconate.', 'Canon 1037'))
  }
  if (petition.milestone === 'Priesthood') {
    checks.push(check('age25', 'At Least 25 Years Old', age >= 25, `${String(age)} on ${petition.plannedDate}.`, 'Canon 1031'))
    checks.push(check('diaconateInterval', 'Six Months After The Diaconate', received.Diaconate !== null && addMonths(received.Diaconate, 6) <= petition.plannedDate, received.Diaconate ? `Deacon since ${received.Diaconate}; planned ${petition.plannedDate}.` : 'Diaconate not received.', 'Canon 1031 §1'))
  }
  const canons: Record<string, string> = { freedom: 'Canon 1036', sacraments: 'Canon 1050', scrutiny: 'Canon 1051', retreat: 'Canon 1039', celibacy: 'Canon 1037', diaconate: 'Canon 1050', letter: '' }
  petition.documents.filter((item) => item.key !== 'celibacy').forEach((item) => { checks.push(check(`doc-${item.key}`, item.label, item.received, item.received ? 'Received.' : 'Not received yet.', canons[item.key] ?? '')) })
  return checks
}

/** The next milestone he may petition for (in order, skipping candidacy for a professed religious), or null with the reason. */
export function nextEligibleMilestone(seminarianId: number): { milestone: MilestoneName | null; reason: string } {
  const person = seminarianById(seminarianId)
  const record = recordOf(seminarianId)
  if (!person || !record) return { milestone: null, reason: 'No record.' }
  const open = openPetitionOf(seminarianId)
  if (open) return { milestone: null, reason: `Your ${open.milestone} petition is still open (${open.status}).` }
  const skipCandidacy = isProfessedReligious(person)
  const next = MILESTONES.find((name) => record.milestones[name] === null && !(name === 'Candidacy' && skipCandidacy))
  if (!next) return { milestone: null, reason: 'Every milestone is received.' }
  if (next === 'Candidacy' && person.stage !== 'Configuration' && person.stage !== 'Discipleship') return { milestone: null, reason: 'Candidacy is asked for from the Discipleship stage.' }
  return { milestone: next, reason: '' }
}
//#endregion
