import { useSession } from '@app/stores/sessionStore'
import { currentSeminarian, seminarianName, writeAudit } from '../access'
import { TODAY, nowStamp } from '../clock'
import { db, nextId } from '../db'
import {
  completedCourses, creditsOf, currentCycle, nextEligibleMilestone, prerequisitesOf, pushNotification, recordOf, runningPlacementOf, sponsorOf, staffNameOf,
  type CompletedCourse, type PrerequisiteStatus,
} from '../derive'
import type {
  ConsentStatus, EvaluationRecord, EvaluationStatus, FormationStage, MilestoneName, NotificationEntry, PetitionStatus, SelfEvaluationStatus, Signature, StageHistoryEntry, WeeklyLog,
} from '../model'
import { ok, refuse } from '../respond'
import { petitionDocuments } from '../seedPhases'

/**
 * The seminarian's own pages (Phase 10): My Home, My Formation, My Evaluations, My Academics. Everything here is read for the signed-in seminarian only;
 * faculty votes and comments, psychological reports and other seminarians are never part of an answer.
 */

//#region Contract
export interface MyTask {
  key: string
  title: string
  detail: string
  dueDate: string | null
  overdue: boolean
  to: string
  /** The evaluation the task opens, when it is one. */
  evaluationId: number | null
}

export interface MyDate {
  key: string
  title: string
  date: string
}

export interface MyHome {
  name: string
  stage: FormationStage
  yearLevel: string
  formator: string
  sponsor: string
  seminary: string
  tasks: MyTask[]
  notifications: NotificationEntry[]
  dates: MyDate[]
}

export interface MyPlacement {
  id: number
  siteName: string
  supervisorName: string
  term: string
  start: string
  end: string
  weeklyTarget: number
  totalTarget: number
  hoursLogged: number
  logs: WeeklyLog[]
}

export interface MyPetition {
  id: number
  milestone: MilestoneName
  petitionDate: string
  plannedDate: string
  status: PetitionStatus
}

export interface MyFormation {
  name: string
  stage: FormationStage
  yearLevel: string
  history: StageHistoryEntry[]
  religiousPath: string[] | null
  religiousStage: string | null
  congregation: string | null
  placement: MyPlacement | null
  petitions: MyPetition[]
  eligible: { milestone: MilestoneName | null; reason: string }
  consent: { status: ConsentStatus; date: string | null }
}

/** The status a seminarian reads for one of his evaluations. */
export type MyEvaluationLabel = 'Self-Evaluation Due' | 'With Formation Team' | 'Ready To Read' | 'Read' | 'Released'

export interface MyEvaluationRow {
  id: number
  cycle: string
  version: number
  label: MyEvaluationLabel
  status: EvaluationStatus
  selfStatus: SelfEvaluationStatus
  selfDue: string | null
  releasedOn: string | null
  /** He may still fill in his self-evaluation. */
  canSelfEvaluate: boolean
  /** The report waits for his reading and signature. */
  canSign: boolean
  /** The report can be read (Ready To Read, Read or Released). */
  canRead: boolean
}

export interface MySelfDimension {
  name: string
  question: string
  rating: number | null
  narrative: string
}

export interface MySelfEvaluation {
  id: number
  cycle: string
  selfDue: string | null
  status: SelfEvaluationStatus
  waiveReason: string | null
  submittedOn: string | null
  locked: boolean
  dimensions: MySelfDimension[]
  goalsReview: string
  lastYearGoals: string
}

export interface MySelfEvaluationInput {
  dimensions: { name: string; rating: number | null; narrative: string }[]
  goalsReview: string
}

export interface MyReportDimension {
  name: string
  criteria: { name: string; rating: number | null }[]
  strengths: string
  growth: string
}

/** A report as he reads it: the form, the recommendation and the signatures; never the faculty votes or comments. */
export interface MyReport {
  id: number
  cycle: string
  version: number
  status: EvaluationStatus
  label: MyEvaluationLabel
  name: string
  sponsor: string
  formator: string
  seminary: string
  ratingScale: string[]
  dimensions: MyReportDimension[]
  goals: string
  recommendation: string | null
  signatures: { formator: Signature | null; admin: Signature | null; seminarian: Signature | null }
  seminarianResponse: string | null
  refusedToSign: boolean
  releasedOn: string | null
  releasedTo: string | null
  canSign: boolean
}

export interface MySignInput {
  refuse: boolean
  response: string
}

export interface MyCurrentCourse {
  id: number
  code: string
  title: string
  area: string
  credits: number
  faculty: string
  semester: string
  /** Shown only when the course's grades are submitted. */
  grade: string | null
}

export interface MyAcademics {
  name: string
  sponsor: string
  seminary: string
  current: MyCurrentCourse[]
  completed: CompletedCourse[]
  credits: { philosophy: number; theology: number; total: number }
  prerequisites: PrerequisiteStatus
}

export interface MyWeeklyLogInput {
  week: number
  dates: string
  hours: number
  activities: string
  reflection: string
}

export interface MyPetitionInput {
  plannedDate: string
  letter: string
}
//#endregion

//#region Rules
/** The question that guides each dimension of the self-evaluation. */
const GUIDING_QUESTIONS: Record<string, string> = {
  Human: 'How have you grown in maturity, self-knowledge, friendships and responsibility this year?',
  Spiritual: 'How faithful have you been to prayer, the sacraments and spiritual direction (attendance only; never internal-forum content)?',
  Intellectual: 'How have you applied yourself to study, and how does it shape your prayer and ministry?',
  Pastoral: 'Where have you served this year, and what have you learned about pastoral charity?',
}

const accountKey = () => useSession.getState().user?.id ?? ''

const cycleLabel = (cycleId: number) => {
  const cycle = db.cycles.find((item) => item.id === cycleId)
  return cycle ? `${cycle.type} ${cycle.year}` : '-'
}

/** The status he reads: his self-evaluation first, then where the report is. */
function labelOf(evaluation: EvaluationRecord): MyEvaluationLabel {
  if (evaluation.status === 'Released' || evaluation.status === 'Acknowledged') return 'Released'
  if (evaluation.status === 'Seminarian Read') return 'Read'
  if (evaluation.status === 'Admin Signed') return 'Ready To Read'
  return evaluation.selfEvaluation.status === 'Pending' ? 'Self-Evaluation Due' : 'With Formation Team'
}

const canSelfEvaluate = (evaluation: EvaluationRecord) =>
  evaluation.selfEvaluation.status === 'Pending' && ['Draft', 'Sent Back', 'Faculty Review'].includes(evaluation.status)

/** His own evaluation, or undefined (another seminarian's id is never answered). */
const ownEvaluation = (id: number) => {
  const person = currentSeminarian()
  return db.evaluations.find((evaluation) => evaluation.id === id && evaluation.seminarianId === person?.id)
}

const placementOf = (seminarianId: number): MyPlacement | null => {
  const placement = runningPlacementOf(seminarianId)
  if (!placement) return null
  return {
    id: placement.id, siteName: placement.siteName, supervisorName: placement.supervisorName, term: placement.term, start: placement.start, end: placement.end, weeklyTarget: placement.weeklyTarget,
    totalTarget: placement.totalTarget, hoursLogged: placement.logs.reduce((sum, log) => sum + log.hours, 0), logs: [...placement.logs].sort((a, b) => b.week - a.week),
  }
}

const notSeminarian = () => refuse(403, 'These Pages Are For Seminarians.')
//#endregion

export const myApi = {
  home: () => {
    const person = currentSeminarian()
    const record = person ? recordOf(person.id) : undefined
    if (!person || !record) return notSeminarian()
    const cycle = currentCycle(person.seminaryId)
    const evaluations = db.evaluations.filter((evaluation) => evaluation.seminarianId === person.id)
    const tasks: MyTask[] = []
    evaluations.filter(canSelfEvaluate).forEach((evaluation) => {
      const due = db.cycles.find((item) => item.id === evaluation.cycleId)?.selfDue ?? null
      tasks.push({ key: `self-${String(evaluation.id)}`, title: 'Complete Self-Evaluation', detail: cycleLabel(evaluation.cycleId), dueDate: due, overdue: due !== null && due < TODAY, to: '/my-self-evaluation', evaluationId: evaluation.id })
    })
    evaluations.filter((evaluation) => evaluation.status === 'Admin Signed').forEach((evaluation) => {
      tasks.push({ key: `sign-${String(evaluation.id)}`, title: 'Read And Sign Evaluation', detail: cycleLabel(evaluation.cycleId), dueDate: null, overdue: false, to: '/my-evaluation-report', evaluationId: evaluation.id })
    })
    const placement = runningPlacementOf(person.id)
    if (placement) tasks.push({ key: 'log', title: "Log This Week's Internship Hours", detail: placement.siteName, dueDate: null, overdue: false, to: '/my-formation', evaluationId: null })
    if (record.consent !== 'Signed') tasks.push({ key: 'consent', title: 'Sign Consent Form', detail: record.consent === 'Revoked' ? 'Consent is revoked.' : 'Consent is not signed yet.', dueDate: null, overdue: false, to: '/my-formation', evaluationId: null })

    const dates: MyDate[] = []
    db.petitions.filter((petition) => petition.seminarianId === person.id && ['Petitioned', 'Voting', 'Sent To Sponsor', 'Called'].includes(petition.status))
      .forEach((petition) => { dates.push({ key: `petition-${String(petition.id)}`, title: `${petition.milestone} (Planned)`, date: petition.plannedDate }) })
    db.semesters.filter((semester) => semester.seminaryId === person.seminaryId && semester.status !== 'Locked' && semester.end >= TODAY)
      .forEach((semester) => { dates.push({ key: `semester-${String(semester.id)}`, title: `End Of ${semester.term} ${semester.year}`, date: semester.end }) })
    if (placement) dates.push({ key: 'placement', title: `Internship Ends · ${placement.siteName}`, date: placement.end })
    if (cycle && cycle.reviewClose >= TODAY) dates.push({ key: 'review', title: `Evaluation Review Closes · ${cycle.year}`, date: cycle.reviewClose })

    return ok<MyHome>({
      name: seminarianName(person), stage: person.stage, yearLevel: person.yearLevel, formator: staffNameOf(person.formatorId), sponsor: sponsorOf(person)?.name ?? '-',
      seminary: db.seminaries.find((seminary) => seminary.id === person.seminaryId)?.name ?? '-',
      tasks: tasks.sort((a, b) => Number(b.overdue) - Number(a.overdue) || (a.dueDate ?? '9999').localeCompare(b.dueDate ?? '9999')),
      notifications: db.notifications.filter((item) => item.accountKey === accountKey()).sort((a, b) => b.at.localeCompare(a.at)).slice(0, 5),
      dates: dates.sort((a, b) => a.date.localeCompare(b.date)),
    })
  },

  formation: () => {
    const person = currentSeminarian()
    const record = person ? recordOf(person.id) : undefined
    if (!person || !record) return notSeminarian()
    const sponsor = sponsorOf(person)
    return ok<MyFormation>({
      name: seminarianName(person), stage: person.stage, yearLevel: person.yearLevel, history: record.stageHistory, religiousPath: record.religiousPath, religiousStage: person.religiousStage,
      congregation: sponsor?.type === 'Religious' ? sponsor.name : null, placement: placementOf(person.id),
      petitions: db.petitions.filter((petition) => petition.seminarianId === person.id).sort((a, b) => b.petitionDate.localeCompare(a.petitionDate))
        .map((petition) => ({ id: petition.id, milestone: petition.milestone, petitionDate: petition.petitionDate, plannedDate: petition.plannedDate, status: petition.status })),
      eligible: nextEligibleMilestone(person.id), consent: { status: record.consent, date: record.consentDate },
    })
  },

  addWeeklyLog: (input: MyWeeklyLogInput) => {
    const person = currentSeminarian()
    const placement = person ? runningPlacementOf(person.id) : undefined
    if (!person || !placement) return refuse(400, 'You Have No Running Internship.')
    if (placement.logs.some((log) => log.week === input.week)) return refuse(409, 'This Week Is Already Logged.')
    placement.logs.push({ id: nextId(placement.logs), week: input.week, dates: input.dates, hours: input.hours, activities: input.activities, reflection: input.reflection, confirmed: false, enteredOn: TODAY })
    placement.activity.push({ at: nowStamp(), by: seminarianName(person), text: `Week ${String(input.week)} logged (${String(input.hours)} hours); pending supervisor confirmation.` })
    return ok(null, 'Saved Successfully. Pending Supervisor Confirmation.')
  },

  submitPetition: (input: MyPetitionInput) => {
    const person = currentSeminarian()
    if (!person) return notSeminarian()
    const eligible = nextEligibleMilestone(person.id)
    if (!eligible.milestone) return refuse(400, eligible.reason || 'You Cannot Petition Now.')
    const religious = sponsorOf(person)?.type === 'Religious'
    db.petitions.push({
      id: nextId(db.petitions), seminaryId: person.seminaryId, seminarianId: person.id, milestone: eligible.milestone, petitionDate: TODAY, plannedDate: input.plannedDate, letter: input.letter,
      status: 'Petitioned', votingOpen: false, votes: [], documents: petitionDocuments(eligible.milestone, religious), recommendation: null, sentOn: null, decision: null, ceremony: null,
      activity: [{ at: nowStamp(), by: seminarianName(person), text: `Petition for ${eligible.milestone} submitted.` }],
    })
    pushNotification(person.seminaryId, 'Milestone', `${seminarianName(person)} petitioned for ${eligible.milestone}.`, '/milestones')
    writeAudit('Create', `Milestone · ${seminarianName(person)} · ${eligible.milestone}`, 'Petition submitted by the seminarian.')
    return ok(null, 'Petition Submitted Successfully.')
  },

  signConsent: (typedName: string) => {
    const person = currentSeminarian()
    const record = person ? recordOf(person.id) : undefined
    if (!person || !record) return notSeminarian()
    if (typedName.trim().toLowerCase() !== seminarianName(person).toLowerCase()) return refuse(400, 'Type Your Full Name Exactly As Shown.')
    record.consent = 'Signed'
    record.consentDate = TODAY
    record.history.push({ at: nowStamp(), by: seminarianName(person), text: 'Consent form signed.' })
    pushNotification(person.seminaryId, 'Status', `${seminarianName(person)} signed the consent form.`, '/seminarians')
    writeAudit('Edit', `Seminarian · ${seminarianName(person)}`, 'Consent form signed.')
    return ok(null, 'Consent Signed Successfully.')
  },

  revokeConsent: () => {
    const person = currentSeminarian()
    const record = person ? recordOf(person.id) : undefined
    if (!person || !record) return notSeminarian()
    if (record.consent !== 'Signed') return refuse(400, 'Consent Is Not Signed.')
    record.consent = 'Revoked'
    record.consentDate = TODAY
    record.history.push({ at: nowStamp(), by: seminarianName(person), text: 'Consent form revoked: releases to the sponsor are blocked.' })
    pushNotification(person.seminaryId, 'Status', `${seminarianName(person)} revoked the consent form; releases to the sponsor are blocked.`, '/seminarians')
    writeAudit('Edit', `Seminarian · ${seminarianName(person)}`, 'Consent form revoked.')
    return ok(null, 'Consent Revoked.')
  },

  evaluations: () => {
    const person = currentSeminarian()
    if (!person) return notSeminarian()
    const rows = db.evaluations.filter((evaluation) => evaluation.seminarianId === person.id)
      .sort((a, b) => b.cycleId - a.cycleId || b.version - a.version)
      .map((evaluation): MyEvaluationRow => {
        const label = labelOf(evaluation)
        return {
          id: evaluation.id, cycle: cycleLabel(evaluation.cycleId), version: evaluation.version, label, status: evaluation.status, selfStatus: evaluation.selfEvaluation.status,
          selfDue: db.cycles.find((cycle) => cycle.id === evaluation.cycleId)?.selfDue ?? null, releasedOn: evaluation.releasedOn,
          canSelfEvaluate: canSelfEvaluate(evaluation), canSign: evaluation.status === 'Admin Signed', canRead: ['Ready To Read', 'Read', 'Released'].includes(label),
        }
      })
    return ok(rows)
  },

  selfEvaluation: (id: number) => {
    const evaluation = ownEvaluation(id)
    if (!evaluation) return refuse(404, 'No Record Found.')
    const self = evaluation.selfEvaluation
    const names = (db.settings[evaluation.seminaryId]?.template.dimensions ?? []).map((dimension) => dimension.name)
    return ok<MySelfEvaluation>({
      id: evaluation.id, cycle: cycleLabel(evaluation.cycleId), selfDue: db.cycles.find((cycle) => cycle.id === evaluation.cycleId)?.selfDue ?? null, status: self.status,
      waiveReason: self.waiveReason, submittedOn: self.submittedOn, locked: !canSelfEvaluate(evaluation),
      dimensions: names.map((name) => ({ name, question: GUIDING_QUESTIONS[name] ?? '', rating: self.dimensions[name]?.rating ?? null, narrative: self.dimensions[name]?.narrative ?? '' })),
      goalsReview: self.goalsReview, lastYearGoals: evaluation.lastYearGoals,
    })
  },

  /** Saves his self-evaluation; `submit` locks it and lets the Formator submit the draft for review. */
  saveSelfEvaluation: (id: number, input: MySelfEvaluationInput, submit: boolean) => {
    const evaluation = ownEvaluation(id)
    const person = currentSeminarian()
    if (!evaluation || !person) return refuse(404, 'No Record Found.')
    if (!canSelfEvaluate(evaluation)) return refuse(400, 'Your Self-Evaluation Is Locked.')
    const self = evaluation.selfEvaluation
    self.dimensions = Object.fromEntries(input.dimensions.map((dimension) => [dimension.name, { rating: dimension.rating ?? 0, narrative: dimension.narrative }]))
    self.goalsReview = input.goalsReview
    if (!submit) return ok(null, 'Draft Saved Successfully.')
    self.status = 'Submitted'
    self.submittedOn = TODAY
    evaluation.activity.push({ at: nowStamp(), by: seminarianName(person), text: 'Self-evaluation submitted.' })
    pushNotification(person.seminaryId, 'Task', `${seminarianName(person)} submitted his self-evaluation; the draft can go to faculty review.`, '/evaluations')
    writeAudit('Edit', `Evaluation ${cycleLabel(evaluation.cycleId)} · ${seminarianName(person)}`, 'Self-evaluation submitted.')
    return ok(null, 'Self-Evaluation Submitted Successfully.')
  },

  report: (id: number) => {
    const evaluation = ownEvaluation(id)
    const person = currentSeminarian()
    if (!evaluation || !person) return refuse(404, 'No Record Found.')
    const label = labelOf(evaluation)
    if (!['Ready To Read', 'Read', 'Released'].includes(label)) return refuse(403, 'This Report Is Still With The Formation Team.')
    const template = db.settings[evaluation.seminaryId]?.template
    return ok<MyReport>({
      id: evaluation.id, cycle: cycleLabel(evaluation.cycleId), version: evaluation.version, status: evaluation.status, label, name: seminarianName(person), sponsor: sponsorOf(person)?.name ?? '-',
      formator: staffNameOf(evaluation.draftAuthorId), seminary: db.seminaries.find((seminary) => seminary.id === person.seminaryId)?.name ?? '-', ratingScale: template?.ratingScale ?? [],
      dimensions: (template?.dimensions ?? []).map((dimension) => {
        const entry = evaluation.dimensions[dimension.name]
        return { name: dimension.name, criteria: dimension.criteria.map((name) => ({ name, rating: entry?.ratings[name] ?? null })), strengths: entry?.strengths ?? '', growth: entry?.growth ?? '' }
      }),
      goals: evaluation.goals, recommendation: evaluation.recommendation, signatures: evaluation.signatures, seminarianResponse: evaluation.seminarianResponse, refusedToSign: evaluation.refusedToSign,
      releasedOn: evaluation.releasedOn, releasedTo: evaluation.releasedTo, canSign: evaluation.status === 'Admin Signed',
    })
  },

  /** Signs the report as read, or refuses to sign with a response; either way it becomes Seminarian Read and goes back to the Admin for release. */
  signReport: (id: number, input: MySignInput) => {
    const evaluation = ownEvaluation(id)
    const person = currentSeminarian()
    if (!evaluation || !person) return refuse(404, 'No Record Found.')
    if (evaluation.status !== 'Admin Signed') return refuse(400, 'This Report Is Not Waiting For Your Signature.')
    if (input.refuse && input.response.trim() === '') return refuse(400, 'A Response Is Required To Refuse To Sign.')
    evaluation.status = 'Seminarian Read'
    evaluation.refusedToSign = input.refuse
    evaluation.seminarianResponse = input.response.trim() === '' ? null : input.response.trim()
    evaluation.signatures = { ...evaluation.signatures, seminarian: input.refuse ? null : { name: seminarianName(person), on: TODAY } }
    evaluation.activity.push({ at: nowStamp(), by: seminarianName(person), text: input.refuse ? 'Refused to sign, with a response.' : 'Signed as read.' })
    pushNotification(person.seminaryId, 'Task', `${seminarianName(person)} ${input.refuse ? 'refused to sign' : 'signed'} his ${cycleLabel(evaluation.cycleId)} evaluation; it can be released.`, '/evaluations')
    writeAudit('Edit', `Evaluation ${cycleLabel(evaluation.cycleId)} · ${seminarianName(person)}`, input.refuse ? 'Seminarian refused to sign, with a response.' : 'Seminarian signed as read.')
    return ok(null, input.refuse ? 'Your Response Was Recorded.' : 'Signed As Read Successfully.')
  },

  academics: () => {
    const person = currentSeminarian()
    if (!person) return notSeminarian()
    const current = db.offerings.flatMap((offering): MyCurrentCourse[] => {
      const semester = db.semesters.find((item) => item.id === offering.semesterId)
      const enrollment = offering.enrollments.find((item) => item.seminarianId === person.id)
      if (!semester || semester.status === 'Locked' || !enrollment) return []
      return [{ id: offering.id, code: offering.code, title: offering.title, area: offering.area, credits: offering.credits, faculty: staffNameOf(offering.facultyId), semester: `${semester.term} ${semester.year}`, grade: offering.submitted ? enrollment.grade : null }]
    })
    return ok<MyAcademics>({
      name: seminarianName(person), sponsor: sponsorOf(person)?.name ?? '-', seminary: db.seminaries.find((seminary) => seminary.id === person.seminaryId)?.name ?? '-',
      current, completed: completedCourses(person.id), credits: creditsOf(person.id), prerequisites: prerequisitesOf(person.id),
    })
  },
}
