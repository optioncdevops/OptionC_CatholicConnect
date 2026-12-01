import { currentSeminaryId, currentStaff, hasGroup, seminarianName, staffName, writeAudit } from '../access'
import { ageOn, nowStamp, TODAY } from '../clock'
import { db } from '../db'
import {
  addHistory, completedCourses, creditsOf, daysBetween, daysInStage, durationText, isProfessedReligious, prerequisitesOf, pushNotification, recordOf, scopeOf, seminarianById,
  sponsorOf, staffNameOf, type CompletedCourse, type PrerequisiteStatus,
} from '../derive'
import {
  MILESTONES, PPF_STAGES, type ChecklistItem, type ConsentStatus, type FormationPath, type FormationStage, type Guardian, type HistoryEntry, type LeaveInfo, type MilestoneName,
  type SeminarianStatus, type SponsorType, type StageHistoryEntry,
} from '../model'
import { ok, refuse } from '../respond'

//#region Contract
export type StatusAction = 'Leave Of Absence' | 'Return From Leave' | 'Withdrawal' | 'Dismissal' | 'Readmission' | 'Minor Seminary Transition'

export interface SeminarianRow {
  id: number
  name: string
  sponsor: string
  sponsorType: SponsorType
  path: FormationPath
  stage: FormationStage
  yearLevel: string
  formatorId: number | null
  formator: string
  status: SeminarianStatus
  /** The status as shown: "Leave - Awaiting Sponsor" while the sponsor has not approved a leave. */
  statusLabel: string
  /** The latest evaluation: cycle year and status, or "-". */
  lastEvaluation: string
}

export interface ProfileEvaluation {
  id: number
  cycle: string
  version: number
  status: string
  releasedOn: string | null
}

export interface ProfilePlacement {
  id: number
  site: string
  siteType: string
  term: string
  status: string
  hours: number
  target: number
}

export interface ProfileMilestone {
  name: MilestoneName
  received: string | null
  /** The status of an open or decided petition for it, or null. */
  petition: string | null
  notApplicable: boolean
}

export interface StageHistoryRow extends StageHistoryEntry {
  days: number
}

export interface SeminarianProfile {
  id: number
  name: string
  email: string
  dateOfBirth: string
  age: number
  path: FormationPath
  stage: FormationStage
  yearLevel: string
  status: SeminarianStatus
  statusLabel: string
  formator: string
  spiritualDirector: string | null
  spiritualDirectorStart: string | null
  spiritualDirectorEnd: string | null
  sponsor: { name: string; type: SponsorType; approvalAuthority: string; vocationDirector: string; contactEmail: string }
  religiousStage: string | null
  religiousPath: string[] | null
  /** `summary` is the Faculty view: Personal (summary), Formation (current stage) and Academics only. */
  scope: 'full' | 'summary'
  canChangeStatus: boolean
  canSeeRestricted: boolean
  actions: StatusAction[]
  phone: string
  address: string
  parish: string
  baptismDate: string
  confirmationDate: string
  guardian: Guardian | null
  consent: ConsentStatus
  consentDate: string | null
  leave: LeaveInfo | null
  transition: { from: string; to: string; date: string; completed: boolean; recommendation: string; newPath: string } | null
  stageHistory: StageHistoryRow[]
  timeInStage: string
  evaluations: ProfileEvaluation[]
  courses: CompletedCourse[]
  credits: { philosophy: number; theology: number; total: number }
  prerequisites: PrerequisiteStatus
  placements: ProfilePlacement[]
  milestones: ProfileMilestone[]
  documents: ChecklistItem[]
  history: HistoryEntry[]
}

export interface ChangeStatusInput {
  action: StatusAction
  effectiveDate: string
  reasonCategory: string
  summary: string
  expectedReturn: string
  fromSeminary: string
  toSeminary: string
  completed: boolean
  recommendation: string
  newPath: string
  notContinuing: boolean
  notContinuingReason: string
}

export interface LookupOption {
  value: string
  label: string
}

export interface SeminarianLookups {
  stages: LookupOption[]
  yearLevels: LookupOption[]
  sponsors: LookupOption[]
  formators: LookupOption[]
  statuses: LookupOption[]
  reasons: { name: string; appliesTo: string[] }[]
  seminaries: LookupOption[]
  seminaryName: string
}
//#endregion

//#region Rules
const statusLabelOf = (status: SeminarianStatus, leave: LeaveInfo | null): string => (status === 'On Leave' && leave?.awaitingSponsor ? 'Leave - Awaiting Sponsor' : status)

/** The latest evaluation of a seminarian: "2026-2027 · Draft", or "-". */
function lastEvaluationOf(seminarianId: number): string {
  const latest = db.evaluations.filter((evaluation) => evaluation.seminarianId === seminarianId)
    .map((evaluation) => ({ evaluation, cycle: db.cycles.find((cycle) => cycle.id === evaluation.cycleId) }))
    .sort((a, b) => (b.cycle?.openedOn ?? '').localeCompare(a.cycle?.openedOn ?? '') || b.evaluation.version - a.evaluation.version)[0]
  return latest ? `${latest.cycle?.year ?? ''} · ${latest.evaluation.status}` : '-'
}

/** The changes Change Status offers for the current status. */
function actionsFor(status: SeminarianStatus, stage: FormationStage): StatusAction[] {
  if (status === 'Active') return ['Leave Of Absence', 'Withdrawal', 'Dismissal', ...(stage === 'Minor Seminary Pathway' ? ['Minor Seminary Transition' as const] : [])]
  if (status === 'On Leave') return ['Return From Leave', 'Withdrawal', 'Dismissal']
  if (status === 'Withdrawn' || status === 'Dismissed') return ['Readmission']
  return []
}

const visible = () => {
  const staff = currentStaff()
  return db.seminarians.filter((person) => person.seminaryId === currentSeminaryId()).filter((person) => scopeOf(staff, person) !== null)
}
//#endregion

export const seminariansApi = {
  list: () => ok<SeminarianRow[]>(visible().map((person) => {
    const sponsor = sponsorOf(person)
    return {
      id: person.id, name: seminarianName(person), sponsor: sponsor?.name ?? '-', sponsorType: sponsor?.type ?? 'Diocesan', path: person.path, stage: person.stage, yearLevel: person.yearLevel,
      formatorId: person.formatorId, formator: staffNameOf(person.formatorId), status: person.status, statusLabel: statusLabelOf(person.status, recordOf(person.id)?.leave ?? null), lastEvaluation: lastEvaluationOf(person.id),
    }
  }).sort((a, b) => a.name.localeCompare(b.name))),

  get: (id: number) => {
    const person = seminarianById(id)
    const staff = currentStaff()
    const scope = person && person.seminaryId === currentSeminaryId() ? scopeOf(staff, person) : null
    const record = recordOf(id)
    if (!person || !record || !scope) {
      if (person) writeAudit('Refused Request', `Seminarian · ${seminarianName(person)}`, 'Refused: the profile is outside the user\'s seminarians.')
      return refuse(403, 'Access Denied. This Seminarian Is Not One Of Yours.')
    }
    const sponsor = sponsorOf(person)
    const full = scope === 'full'
    const cycleOf = (cycleId: number) => db.cycles.find((cycle) => cycle.id === cycleId)
    const profile: SeminarianProfile = {
      id, name: seminarianName(person), email: person.email, dateOfBirth: person.dateOfBirth, age: ageOn(person.dateOfBirth), path: person.path, stage: person.stage, yearLevel: person.yearLevel,
      status: person.status, statusLabel: statusLabelOf(person.status, record.leave), formator: staffNameOf(person.formatorId), spiritualDirector: full ? person.spiritualDirector : null,
      spiritualDirectorStart: full ? record.spiritualDirectorStart : null, spiritualDirectorEnd: full ? record.spiritualDirectorEnd : null,
      sponsor: { name: sponsor?.name ?? '-', type: sponsor?.type ?? 'Diocesan', approvalAuthority: sponsor?.approvalAuthority ?? '-', vocationDirector: sponsor?.vocationDirector ?? '-', contactEmail: sponsor?.contactEmail ?? '-' },
      religiousStage: person.religiousStage, religiousPath: record.religiousPath, scope, canChangeStatus: full && hasGroup(staff, 'Formation Decisions'), canSeeRestricted: staff?.confidential ?? false,
      actions: actionsFor(person.status, person.stage),
      phone: full ? record.phone : '', address: full ? `${record.address}, ${record.city}, ${record.state}` : '', parish: record.parish, baptismDate: full ? record.baptismDate : '',
      confirmationDate: full ? record.confirmationDate : '', guardian: full ? record.guardian : null, consent: record.consent, consentDate: record.consentDate, leave: record.leave, transition: record.transition,
      stageHistory: (full ? record.stageHistory : record.stageHistory.slice(-1)).map((entry) => ({ ...entry, days: Math.max(0, daysBetween(entry.start, entry.end ?? TODAY) - entry.pausedDays) })),
      timeInStage: durationText(daysInStage(id)),
      evaluations: full ? db.evaluations.filter((evaluation) => evaluation.seminarianId === id).map((evaluation) => {
        const cycle = cycleOf(evaluation.cycleId)
        return { id: evaluation.id, cycle: `${cycle?.type ?? ''} ${cycle?.year ?? ''}`.trim(), version: evaluation.version, status: evaluation.status, releasedOn: evaluation.releasedOn }
      }).sort((a, b) => b.cycle.localeCompare(a.cycle) || b.version - a.version) : [],
      courses: completedCourses(id), credits: creditsOf(id), prerequisites: prerequisitesOf(id),
      placements: full ? db.placements.filter((placement) => placement.seminarianId === id).map((placement) => ({
        id: placement.id, site: placement.siteName, siteType: placement.siteType, term: placement.term, status: placement.status, hours: placement.logs.reduce((sum, log) => sum + log.hours, 0), target: placement.totalTarget,
      })) : [],
      milestones: full ? MILESTONES.map((name) => {
        const petition = db.petitions.filter((item) => item.seminarianId === id && item.milestone === name).sort((a, b) => b.petitionDate.localeCompare(a.petitionDate))[0]
        return { name, received: record.milestones[name], petition: petition && petition.status !== 'Received' ? petition.status : null, notApplicable: name === 'Candidacy' && isProfessedReligious(person) }
      }) : [],
      documents: full ? record.documents : [],
      history: full ? [...record.history].sort((a, b) => b.at.localeCompare(a.at)) : [],
    }
    return ok(profile)
  },

  lookups: () => {
    const seminaryId = currentSeminaryId()
    const settings = db.settings[seminaryId]
    const option = (value: string) => ({ value, label: value })
    return ok<SeminarianLookups>({
      stages: [...PPF_STAGES, 'Minor Seminary Pathway'].map(option),
      yearLevels: (settings?.yearLevels ?? []).map((level) => option(level.name)),
      sponsors: db.sponsors.map((sponsor) => option(sponsor.name)),
      formators: db.staff.filter((member) => member.roles.includes('Formator') && member.seminaryIds.includes(seminaryId)).map((member) => ({ value: String(member.id), label: staffName(member) })),
      statuses: (['Active', 'On Leave', 'Withdrawn', 'Dismissed', 'Ordained/Closed', 'Transitioned'] satisfies SeminarianStatus[]).map(option),
      reasons: (settings?.reasons ?? []).map((reason) => ({ name: reason.name, appliesTo: reason.appliesTo })),
      seminaries: db.seminaries.map((seminary) => option(seminary.name)),
      seminaryName: db.seminaries.find((seminary) => seminary.id === seminaryId)?.name ?? '',
    })
  },

  changeStatus: (id: number, input: ChangeStatusInput) => {
    const person = seminarianById(id)
    const record = recordOf(id)
    const staff = currentStaff()
    if (!person || !record || scopeOf(staff, person) !== 'full') return refuse(404, 'No Record Found.')
    if (!hasGroup(staff, 'Formation Decisions')) return refuse(403, 'You Need The Formation Decisions Group To Change The Status.')
    if (!actionsFor(person.status, person.stage).includes(input.action)) return refuse(400, `${input.action} Is Not Possible For A Seminarian Who Is ${person.status}.`)
    const current = record.stageHistory.at(-1)
    const reason = input.reasonCategory ? ` (${input.reasonCategory})` : ''
    let text = ''
    switch (input.action) {
      case 'Leave Of Absence':
        person.status = 'On Leave'
        record.leave = { start: input.effectiveDate, expectedReturn: input.expectedReturn, awaitingSponsor: true }
        text = `Leave Of Absence from ${input.effectiveDate}${reason}; expected return ${input.expectedReturn}; waiting for the sponsor's approval.`
        break
      case 'Return From Leave':
        if (current && record.leave) current.pausedDays += Math.max(0, daysBetween(record.leave.start, input.effectiveDate))
        person.status = 'Active'
        record.leave = null
        text = `Returned from leave on ${input.effectiveDate}; the days of leave do not count in the stage.`
        break
      case 'Withdrawal':
      case 'Dismissal':
        person.status = input.action === 'Withdrawal' ? 'Withdrawn' : 'Dismissed'
        if (current && !current.end) current.end = input.effectiveDate
        record.leave = null
        text = `${input.action} effective ${input.effectiveDate}${reason}.`
        break
      case 'Readmission':
        person.status = 'Active'
        record.stageHistory.push({ stage: person.stage, yearLevel: person.yearLevel, start: input.effectiveDate, end: null, pausedDays: 0 })
        text = `Readmitted on ${input.effectiveDate} in ${person.stage} (${person.yearLevel}).`
        break
      case 'Minor Seminary Transition':
        person.status = 'Transitioned'
        if (current && !current.end) current.end = input.effectiveDate
        record.transition = {
          from: input.fromSeminary, to: input.notContinuing ? '-' : input.toSeminary, date: input.effectiveDate, completed: input.completed,
          recommendation: input.notContinuing ? input.notContinuingReason : input.recommendation, newPath: input.notContinuing ? 'Not Continuing' : input.newPath,
        }
        text = input.notContinuing
          ? `Minor Seminary Transition on ${input.effectiveDate}: not continuing (${input.notContinuingReason}); record closed.`
          : `Minor Seminary Transition on ${input.effectiveDate}: from ${input.fromSeminary} to ${input.toSeminary}, new path ${input.newPath}.`
        break
    }
    addHistory(id, `${text} Summary: ${input.summary}`)
    writeAudit('Edit', `Seminarian · ${seminarianName(person)}`, `${input.action} recorded; sponsor notified.`, 'Formation Decisions')
    pushNotification(person.seminaryId, 'Status', `${seminarianName(person)}: ${input.action.toLowerCase()} recorded.`, '/seminarians')
    return ok(null, 'Status Changed. Sponsor Notified.')
  },

  /** Prototype only: the sponsor approves a leave in its own portal. */
  simulateLeaveApproved: (id: number) => {
    const record = recordOf(id)
    const person = seminarianById(id)
    if (!person || !record?.leave) return refuse(400, 'There Is No Leave Waiting For The Sponsor.')
    record.leave.awaitingSponsor = false
    record.history.push({ at: nowStamp(), by: sponsorOf(person)?.name ?? 'Sponsor', text: 'The sponsor approved the leave of absence.' })
    return ok(null, 'Leave Approved By The Sponsor.')
  },

  /** Opens a document of the file (prototype: nothing is downloaded); the psychological report needs the Confidential Documents right and every view is logged. */
  openDocument: (id: number, key: string) => {
    const person = seminarianById(id)
    const item = recordOf(id)?.documents.find((entry) => entry.key === key)
    if (!person || !item?.fileName) return refuse(404, 'No Record Found.')
    if (item.restricted) {
      if (!currentStaff()?.confidential) {
        writeAudit('Refused Request', `Seminarian · ${seminarianName(person)}`, `Refused: ${item.label} needs the Confidential Documents right.`)
        return refuse(403, 'This Document Requires The Confidential Documents Right.')
      }
      writeAudit('Sensitive View', `Seminarian · ${seminarianName(person)}`, `Confidential document viewed: ${item.label}.`, 'Formation Decisions')
      return ok(item.fileName, 'Document Opened. The View Was Written To The Audit Log.')
    }
    return ok(item.fileName, 'Document Opened.')
  },
}

