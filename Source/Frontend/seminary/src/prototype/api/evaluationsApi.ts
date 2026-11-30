import { currentSeminaryId, currentStaff, currentUserName, hasGroup, isAdmin, seminarianName, writeAudit } from '../access'
import { TODAY, nowStamp } from '../clock'
import { db, nextId } from '../db'
import {
  addHistory, completedCourses, creditsOf, currentCycle, isSpiritualDirectorOf, pushNotification, recordOf, seminarianById, sponsorOf, staffNameOf, type CompletedCourse,
} from '../derive'
import type {
  ActivityEntry, ConsentStatus, CycleType, DimensionEntry, EvaluationComment, EvaluationCycle, EvaluationRecord, EvaluationStatus, EvaluationTemplate, EvaluationVote, FacultyVote,
  FormationStage, Seminarian, StaffMember,
} from '../model'
import { ok, refuse } from '../respond'

/**
 * Evaluations (Phase 6): cycles, the Formator's draft, the faculty review with votes and comments, the Admin's recommendation and signature, the
 * seminarian's reading, the release to the sponsor and the sponsor's acknowledgment. A staff member recorded as the seminarian's spiritual director is
 * excluded from his evaluations: every attempt is refused and written to the Audit Log.
 */

//#region Contract
export interface EvaluationRow {
  id: number
  seminarianId: number
  seminarian: string
  sponsor: string
  stage: FormationStage
  cycle: string
  formator: string
  selfEvaluation: string
  votes: string
  status: EvaluationStatus
  dueDate: string
  overdue: boolean
  releasedOn: string | null
  acknowledgedBy: string | null
  acknowledgedOn: string | null
  hasReply: boolean
  version: number
  /** The signed-in staff member is his spiritual director: the row shows a lock and has no action. */
  locked: boolean
}

export interface EvaluationListAnswer {
  rows: EvaluationRow[]
  banner: string | null
  canOpenCycle: boolean
}

export interface OpenCycleLookups {
  templateVersion: number
  stages: string[]
  yearLevels: string[]
  seminarians: { id: number; name: string; stage: string; yearLevel: string }[]
}

export interface OpenCycleInput {
  type: CycleType
  year: string
  templateVersion: number
  selfDue: string
  draftDue: string
  reviewClose: string
  scope: 'all' | 'stage' | 'yearLevel' | 'pick'
  stage: string
  yearLevel: string
  seminarianIds: number[]
}

export interface ReleaseCheck {
  label: string
  ok: boolean
}

export interface EvaluationPermissions {
  canEditDraft: boolean
  canSubmit: boolean
  submitBlockedReason: string | null
  canWaive: boolean
  canCommentVote: boolean
  canCloseReview: boolean
  canSendBack: boolean
  canSign: boolean
  signBlockedReason: string | null
  canSimulateRead: boolean
  canRelease: boolean
  releaseChecklist: ReleaseCheck[]
  canCorrect: boolean
  canPrint: boolean
}

export interface EvaluationDetail extends EvaluationRecord {
  seminarian: string
  sponsor: string
  authority: string
  stage: FormationStage
  yearLevel: string
  formator: string
  draftAuthor: string
  cycle: EvaluationCycle
  template: EvaluationTemplate
  intellectual: { courses: CompletedCourse[]; credits: { philosophy: number; theology: number; total: number } }
  pastoral: { id: number; site: string; term: string; comment: string; reviewedOn: string }[]
  consent: ConsentStatus
  versions: { id: number; version: number; status: EvaluationStatus; releasedOn: string | null }[]
  votersTotal: number
  myVote: EvaluationVote | null
  permissions: EvaluationPermissions
}

export interface DraftInput {
  dimensions: Record<string, DimensionEntry>
  goals: string
}
//#endregion

//#region Rules
const RECOMMENDATIONS_NEED_SIGN = 'Choose A Recommendation Before Signing.'

const ofSeminary = () => db.evaluations.filter((evaluation) => evaluation.seminaryId === currentSeminaryId())
const cycleOf = (evaluation: EvaluationRecord) => db.cycles.find((cycle) => cycle.id === evaluation.cycleId)
const cycleLabel = (cycle: EvaluationCycle | undefined) => (cycle ? `${cycle.type} ${cycle.year}` : '-')
const log = (evaluation: EvaluationRecord, text: string) => { evaluation.activity.push({ at: nowStamp(), by: currentUserName(), text } satisfies ActivityEntry) }
const formationDecisions = (staff: StaffMember | undefined) => hasGroup(staff, 'Formation Decisions')

/** Staff who comment and vote on a seminarian's evaluation: active Formators and Faculty of the seminary, without his spiritual director. */
function votersOf(person: Seminarian): StaffMember[] {
  return db.staff.filter((member) => member.seminaryIds.includes(person.seminaryId) && member.startDate <= TODAY && (member.endDate === null || member.endDate >= TODAY)
    && (member.roles.includes('Formator') || member.roles.includes('Faculty')) && member.id !== person.spiritualDirectorStaffId)
}

/** Admin sees every evaluation; a Formator his own seminarians and every one in Faculty Review; Faculty only those in Faculty Review. */
function visibleTo(staff: StaffMember | undefined, evaluation: EvaluationRecord, person: Seminarian): boolean {
  if (!staff || !staff.seminaryIds.includes(person.seminaryId)) return false
  if (isAdmin(staff)) return true
  if (evaluation.status === 'Faculty Review') return staff.roles.includes('Formator') || staff.roles.includes('Faculty')
  return staff.roles.includes('Formator') && person.formatorId === staff.id
}

/** A signature of the seed may hold only the role; the display shows the person. */
const signatureName = (name: string, fallback: string) => (name === 'Formator' || name === 'Seminarian' ? fallback : name)

const selfText = (evaluation: EvaluationRecord) => evaluation.selfEvaluation.status

function permissionsOf(staff: StaffMember | undefined, evaluation: EvaluationRecord, person: Seminarian): EvaluationPermissions {
  const decisions = formationDecisions(staff)
  const editable = evaluation.status === 'Draft' || evaluation.status === 'Sent Back'
  const writer = staff !== undefined && (evaluation.draftAuthorId === staff.id || person.formatorId === staff.id || decisions)
  const canEditDraft = editable && writer
  const selfReady = evaluation.selfEvaluation.status !== 'Pending'
  const consent = recordOf(person.id)?.consent ?? 'Not Signed'
  const releaseChecklist: ReleaseCheck[] = [
    { label: 'Admin Signature', ok: evaluation.signatures.admin !== null },
    { label: 'Seminarian Read Or Refusal Recorded', ok: evaluation.signatures.seminarian !== null || evaluation.refusedToSign },
    { label: `Consent Form Signed (${consent})`, ok: consent === 'Signed' },
  ]
  const newer = db.evaluations.some((item) => item.correctionOf === evaluation.id)
  const wroteDraft = staff !== undefined && evaluation.draftAuthorId === staff.id
  return {
    canEditDraft,
    canSubmit: canEditDraft && selfReady,
    submitBlockedReason: canEditDraft && !selfReady ? 'Submit Opens When The Self-Evaluation Is Submitted Or Waived.' : null,
    canWaive: decisions && editable && evaluation.selfEvaluation.status === 'Pending',
    canCommentVote: evaluation.status === 'Faculty Review' && !evaluation.reviewClosed && staff !== undefined && (staff.roles.includes('Formator') || staff.roles.includes('Faculty')),
    canCloseReview: decisions && evaluation.status === 'Faculty Review' && !evaluation.reviewClosed,
    canSendBack: decisions && evaluation.status === 'Faculty Review' && evaluation.reviewClosed,
    canSign: decisions && evaluation.status === 'Faculty Review' && evaluation.reviewClosed && !wroteDraft,
    signBlockedReason: decisions && evaluation.status === 'Faculty Review' && evaluation.reviewClosed && wroteDraft ? 'You Wrote This Draft And Cannot Sign It As Admin.' : null,
    canSimulateRead: decisions && evaluation.status === 'Admin Signed',
    canRelease: decisions && evaluation.status === 'Seminarian Read',
    releaseChecklist,
    canCorrect: decisions && (evaluation.status === 'Released' || evaluation.status === 'Acknowledged') && !newer,
    canPrint: evaluation.status === 'Released' || evaluation.status === 'Acknowledged',
  }
}

function toRow(staff: StaffMember | undefined, evaluation: EvaluationRecord, person: Seminarian): EvaluationRow {
  const cycle = cycleOf(evaluation)
  return {
    id: evaluation.id, seminarianId: person.id, seminarian: seminarianName(person), sponsor: sponsorOf(person)?.name ?? '-', stage: person.stage, cycle: cycleLabel(cycle),
    formator: staffNameOf(person.formatorId), selfEvaluation: selfText(evaluation), votes: `${String(evaluation.votes.length)}/${String(votersOf(person).length)}`, status: evaluation.status,
    dueDate: evaluation.dueDate, overdue: (evaluation.status === 'Draft' || evaluation.status === 'Sent Back') && evaluation.dueDate < TODAY, releasedOn: evaluation.releasedOn,
    acknowledgedBy: evaluation.acknowledgedBy, acknowledgedOn: evaluation.acknowledgedOn, hasReply: Boolean(evaluation.sponsorReply), version: evaluation.version,
    locked: isSpiritualDirectorOf(staff?.id, person.id),
  }
}

/** The evaluation and its seminarian when the signed-in staff member may act on it; a spiritual director is refused and the attempt is logged. */
function access(id: number): { evaluation: EvaluationRecord; person: Seminarian; staff: StaffMember } | { refused: Promise<never> } {
  const staff = currentStaff()
  const evaluation = ofSeminary().find((item) => item.id === id)
  const person = evaluation ? seminarianById(evaluation.seminarianId) : undefined
  if (!staff || !evaluation || !person || !visibleTo(staff, evaluation, person)) return { refused: refuse(404, 'No Record Found.') }
  if (isSpiritualDirectorOf(staff.id, person.id)) {
    writeAudit('Refused Request', `Evaluation ${cycleLabel(cycleOf(evaluation))} · ${seminarianName(person)}`, 'Refused: spiritual director attempted to open or act on the evaluation.')
    return { refused: refuse(403, 'Excluded: You Are Recorded As His Spiritual Director.') }
  }
  return { evaluation, person, staff }
}

const recordName = (evaluation: EvaluationRecord, person: Seminarian) => `Evaluation ${cycleLabel(cycleOf(evaluation))} · ${seminarianName(person)}`

function toDetail(staff: StaffMember, evaluation: EvaluationRecord, person: Seminarian): EvaluationDetail {
  const cycle = cycleOf(evaluation) ?? currentCycle(person.seminaryId)
  const settings = db.settings[person.seminaryId]
  const sponsor = sponsorOf(person)
  const author = staffNameOf(evaluation.draftAuthorId ?? person.formatorId)
  const name = seminarianName(person)
  return {
    ...evaluation,
    signatures: {
      formator: evaluation.signatures.formator ? { ...evaluation.signatures.formator, name: signatureName(evaluation.signatures.formator.name, author) } : null,
      admin: evaluation.signatures.admin,
      seminarian: evaluation.signatures.seminarian ? { ...evaluation.signatures.seminarian, name: signatureName(evaluation.signatures.seminarian.name, name) } : null,
    },
    seminarian: name, sponsor: sponsor?.name ?? '-', authority: sponsor?.approvalAuthority ?? '-', stage: person.stage, yearLevel: person.yearLevel, formator: staffNameOf(person.formatorId), draftAuthor: author,
    cycle: cycle ?? { id: 0, seminaryId: person.seminaryId, type: 'Annual', year: '-', templateVersion: 1, selfDue: '', draftDue: '', reviewClose: '', openedOn: '', openedBy: '' },
    template: settings?.template ?? { version: 1, savedOn: '', ratingScale: [], dimensions: [], narrativeFields: [], recommendations: [] },
    intellectual: { courses: completedCourses(person.id), credits: creditsOf(person.id) },
    pastoral: db.placements.filter((placement) => placement.seminarianId === person.id && placement.review?.attachToEvaluation)
      .map((placement) => ({ id: placement.id, site: placement.siteName, term: placement.term, comment: placement.review?.comment ?? '', reviewedOn: placement.review?.on ?? '' })),
    consent: recordOf(person.id)?.consent ?? 'Not Signed',
    versions: db.evaluations.filter((item) => item.seminarianId === person.id && item.cycleId === evaluation.cycleId).sort((a, b) => a.version - b.version)
      .map((item) => ({ id: item.id, version: item.version, status: item.status, releasedOn: item.releasedOn })),
    votersTotal: votersOf(person).length,
    myVote: evaluation.votes.find((vote) => vote.staffId === staff.id) ?? null,
    permissions: permissionsOf(staff, evaluation, person),
  }
}

const emptyDimensions = (template: EvaluationTemplate | undefined): Record<string, DimensionEntry> =>
  Object.fromEntries((template?.dimensions ?? []).map((dimension) => [dimension.name, { ratings: {}, strengths: '', growth: '' }]))
//#endregion

export const evaluationsApi = {
  list: () => {
    const staff = currentStaff()
    if (!staff) return refuse(403, 'Evaluations Are For Staff.')
    const seminaryId = currentSeminaryId()
    const rows = ofSeminary().flatMap((evaluation) => {
      const person = seminarianById(evaluation.seminarianId)
      return person && visibleTo(staff, evaluation, person) ? [toRow(staff, evaluation, person)] : []
    }).sort((a, b) => b.dueDate.localeCompare(a.dueDate) || a.seminarian.localeCompare(b.seminarian) || a.version - b.version)
    const cycle = currentCycle(seminaryId)
    const covered = new Set(db.evaluations.filter((evaluation) => evaluation.cycleId === cycle?.id).map((evaluation) => evaluation.seminarianId))
    const missing = isAdmin(staff) ? db.seminarians.filter((person) => person.seminaryId === seminaryId && person.status === 'Active' && !covered.has(person.id)) : []
    const banner = missing.length > 0 && cycle
      ? `${String(missing.length)} active seminarian${missing.length === 1 ? ' has' : 's have'} no released evaluation for ${cycle.year}: ${missing.map(seminarianName).join(', ')}.`
      : null
    return ok<EvaluationListAnswer>({ rows, banner, canOpenCycle: formationDecisions(staff) })
  },

  get: (id: number) => {
    const found = access(id)
    if ('refused' in found) return found.refused
    return ok(toDetail(found.staff, found.evaluation, found.person))
  },

  /** The spiritual director tried to open a locked row: refused and logged. */
  attemptLocked: (id: number) => {
    const found = access(id)
    return 'refused' in found ? found.refused : refuse(400, 'This Evaluation Is Not Locked For You.')
  },

  openCycleLookups: () => {
    const seminaryId = currentSeminaryId()
    const active = db.seminarians.filter((person) => person.seminaryId === seminaryId && person.status === 'Active')
    return ok<OpenCycleLookups>({
      templateVersion: db.settings[seminaryId]?.template.version ?? 1,
      stages: [...new Set(active.map((person) => person.stage))],
      yearLevels: (db.settings[seminaryId]?.yearLevels ?? []).map((level) => level.name).filter((level) => active.some((person) => person.yearLevel === level)),
      seminarians: active.map((person) => ({ id: person.id, name: seminarianName(person), stage: person.stage, yearLevel: person.yearLevel })),
    })
  },

  openCycle: (input: OpenCycleInput) => {
    const staff = currentStaff()
    if (!formationDecisions(staff)) return refuse(403, 'You Need The Formation Decisions Group To Open A Cycle.')
    const seminaryId = currentSeminaryId()
    const active = db.seminarians.filter((person) => person.seminaryId === seminaryId && person.status === 'Active')
    const chosen = active.filter((person) => input.scope === 'all' || (input.scope === 'stage' && person.stage === input.stage)
      || (input.scope === 'yearLevel' && person.yearLevel === input.yearLevel) || (input.scope === 'pick' && input.seminarianIds.includes(person.id)))
    if (chosen.length === 0) return refuse(400, 'No Active Seminarian Matches This Choice.')
    let cycle = db.cycles.find((item) => item.seminaryId === seminaryId && item.type === input.type && item.year === input.year)
    if (!cycle) {
      cycle = { id: nextId(db.cycles), seminaryId, type: input.type, year: input.year, templateVersion: input.templateVersion, selfDue: input.selfDue, draftDue: input.draftDue, reviewClose: input.reviewClose, openedOn: TODAY, openedBy: currentUserName() }
      db.cycles.push(cycle)
    }
    const cycleId = cycle.id
    const template = db.settings[seminaryId]?.template
    const added = chosen.filter((person) => !db.evaluations.some((item) => item.cycleId === cycleId && item.seminarianId === person.id))
    added.forEach((person) => {
      const last = db.evaluations.filter((item) => item.seminarianId === person.id && item.cycleId !== cycleId && item.goals).sort((a, b) => (b.releasedOn ?? '').localeCompare(a.releasedOn ?? ''))[0]
      db.evaluations.push({
        id: nextId(db.evaluations), seminaryId, cycleId, seminarianId: person.id, version: 1, correctionOf: null, status: 'Draft', dueDate: input.draftDue, draftAuthorId: person.formatorId,
        dimensions: emptyDimensions(template), goals: '', lastYearGoals: last?.goals ?? '', selfEvaluation: { status: 'Pending', waiveReason: null, submittedOn: null, dimensions: {}, goalsReview: '' },
        votes: [], comments: [], reviewClosed: false, sentBackComments: null, recommendation: null, signatures: { formator: null, admin: null, seminarian: null },
        seminarianResponse: null, refusedToSign: false, releasedOn: null, releasedTo: null, acknowledgedBy: null, acknowledgedOn: null, sponsorReply: null,
        activity: [{ at: nowStamp(), by: currentUserName(), text: `Cycle ${input.type} ${input.year} opened.` }],
      })
      if (person.hasAccount) pushNotification(seminaryId, 'Due Date', `Your self-evaluation for ${input.year} is due on ${input.selfDue}.`, '/my-evaluations', `seminarian-${String(person.id)}`)
    })
    pushNotification(seminaryId, 'Task', `Evaluation cycle ${input.type} ${input.year} opened for ${String(added.length)} seminarians; drafts are due on ${input.draftDue}.`, '/evaluations')
    writeAudit('Create', `Evaluation Cycle · ${input.type} ${input.year}`, `Cycle opened for ${String(added.length)} seminarians.`, 'Formation Decisions')
    return ok(cycleId, `Cycle Opened For ${String(added.length)} Seminarians.`)
  },

  saveDraft: (id: number, input: DraftInput) => {
    const found = access(id)
    if ('refused' in found) return found.refused
    const { evaluation, person, staff } = found
    if (!permissionsOf(staff, evaluation, person).canEditDraft) return refuse(403, 'You Cannot Edit This Draft.')
    evaluation.dimensions = input.dimensions
    evaluation.goals = input.goals
    log(evaluation, 'Draft saved.')
    writeAudit('Edit', recordName(evaluation, person), 'Draft saved.')
    return ok(null, 'Saved Successfully.')
  },

  submit: (id: number, input: DraftInput) => {
    const found = access(id)
    if ('refused' in found) return found.refused
    const { evaluation, person, staff } = found
    const rights = permissionsOf(staff, evaluation, person)
    if (!rights.canSubmit) return refuse(400, rights.submitBlockedReason ?? 'You Cannot Submit This Draft.')
    evaluation.dimensions = input.dimensions
    evaluation.goals = input.goals
    evaluation.status = 'Faculty Review'
    evaluation.reviewClosed = false
    evaluation.draftAuthorId = staff.id
    evaluation.signatures.formator = { name: staffNameOf(staff.id), on: TODAY }
    log(evaluation, 'Submitted for faculty review.')
    pushNotification(person.seminaryId, 'Task', `${seminarianName(person)}'s evaluation is open for faculty review and votes.`, '/evaluations')
    writeAudit('Edit', recordName(evaluation, person), 'Submitted for faculty review.')
    return ok(null, 'Submitted For Faculty Review.')
  },

  waiveSelf: (id: number, reason: string) => {
    const found = access(id)
    if ('refused' in found) return found.refused
    const { evaluation, person, staff } = found
    if (!permissionsOf(staff, evaluation, person).canWaive) return refuse(403, 'You Cannot Waive This Self-Evaluation.')
    evaluation.selfEvaluation = { ...evaluation.selfEvaluation, status: 'Waived', waiveReason: reason }
    log(evaluation, `Self-evaluation waived: ${reason}`)
    writeAudit('Edit', recordName(evaluation, person), 'Self-evaluation waived by Admin.', 'Formation Decisions')
    return ok(null, 'Self-Evaluation Waived.')
  },

  comment: (id: number, text: string) => {
    const found = access(id)
    if ('refused' in found) return found.refused
    const { evaluation, person, staff } = found
    if (!permissionsOf(staff, evaluation, person).canCommentVote) return refuse(403, 'Comments Are Closed.')
    evaluation.comments.push({ staffId: staff.id, name: staffNameOf(staff.id), text, at: nowStamp() } satisfies EvaluationComment)
    writeAudit('Edit', recordName(evaluation, person), 'Faculty comment added.')
    return ok(null, 'Comment Added.')
  },

  vote: (id: number, vote: FacultyVote, comment: string) => {
    const found = access(id)
    if ('refused' in found) return found.refused
    const { evaluation, person, staff } = found
    if (!permissionsOf(staff, evaluation, person).canCommentVote) return refuse(403, 'Voting Is Closed.')
    const entry: EvaluationVote = { staffId: staff.id, name: staffNameOf(staff.id), vote, comment, at: nowStamp() }
    const index = evaluation.votes.findIndex((item) => item.staffId === staff.id)
    if (index >= 0) evaluation.votes[index] = entry
    else evaluation.votes.push(entry)
    writeAudit('Edit', recordName(evaluation, person), `Vote: ${vote}.`)
    return ok(null, index >= 0 ? 'Vote Updated.' : 'Vote Recorded.')
  },

  closeReview: (id: number) => {
    const found = access(id)
    if ('refused' in found) return found.refused
    const { evaluation, person, staff } = found
    if (!permissionsOf(staff, evaluation, person).canCloseReview) return refuse(403, 'You Cannot Close This Review.')
    evaluation.reviewClosed = true
    log(evaluation, `Faculty review closed with ${String(evaluation.votes.length)} votes.`)
    writeAudit('Edit', recordName(evaluation, person), 'Faculty review closed.', 'Formation Decisions')
    return ok(null, 'Review Closed.')
  },

  sendBack: (id: number, comments: string) => {
    const found = access(id)
    if ('refused' in found) return found.refused
    const { evaluation, person, staff } = found
    if (!permissionsOf(staff, evaluation, person).canSendBack) return refuse(403, 'You Cannot Send This Evaluation Back.')
    evaluation.status = 'Sent Back'
    evaluation.sentBackComments = comments
    evaluation.reviewClosed = false
    log(evaluation, `Sent back to the Formator: ${comments}`)
    pushNotification(person.seminaryId, 'Sent Back', `${seminarianName(person)}'s evaluation was sent back to the Formator.`, '/evaluations')
    writeAudit('Edit', recordName(evaluation, person), 'Sent back to the Formator with comments.', 'Formation Decisions')
    return ok(null, 'Sent Back To The Formator.')
  },

  sign: (id: number, recommendation: string) => {
    const found = access(id)
    if ('refused' in found) return found.refused
    const { evaluation, person, staff } = found
    const rights = permissionsOf(staff, evaluation, person)
    if (rights.signBlockedReason) return refuse(400, rights.signBlockedReason)
    if (!rights.canSign) return refuse(403, 'You Cannot Sign This Evaluation.')
    if (!recommendation) return refuse(400, RECOMMENDATIONS_NEED_SIGN)
    evaluation.recommendation = recommendation
    evaluation.status = 'Admin Signed'
    evaluation.signatures.admin = { name: staffNameOf(staff.id), on: TODAY }
    log(evaluation, `Signed by the Admin; recommendation: ${recommendation}.`)
    if (person.hasAccount) pushNotification(person.seminaryId, 'Task', 'Your evaluation is ready for you to read and sign.', '/my-evaluations', `seminarian-${String(person.id)}`)
    writeAudit('Edit', recordName(evaluation, person), `Signed as Admin (${recommendation}).`, 'Formation Decisions')
    return ok(null, 'Signed Successfully.')
  },

  /** Prototype only: what the seminarian does on his own pages (sign as read, or refuse with a response). */
  simulateRead: (id: number, refused: boolean, response: string) => {
    const found = access(id)
    if ('refused' in found) return found.refused
    const { evaluation, person, staff } = found
    if (!permissionsOf(staff, evaluation, person).canSimulateRead) return refuse(400, 'Only A Signed Evaluation Waits For The Seminarian.')
    evaluation.status = 'Seminarian Read'
    evaluation.refusedToSign = refused
    evaluation.seminarianResponse = response || null
    evaluation.signatures.seminarian = refused ? null : { name: seminarianName(person), on: TODAY }
    log(evaluation, refused ? 'The seminarian refused to sign and gave a response (simulated).' : 'The seminarian signed as read (simulated).')
    return ok(null, refused ? 'Refusal Recorded.' : 'Signed As Read.')
  },

  release: (id: number) => {
    const found = access(id)
    if ('refused' in found) return found.refused
    const { evaluation, person, staff } = found
    const rights = permissionsOf(staff, evaluation, person)
    if (!rights.canRelease) return refuse(403, 'You Cannot Release This Evaluation.')
    const missing = rights.releaseChecklist.filter((item) => !item.ok)
    if (missing.length > 0) return refuse(400, `Release Is Blocked: ${missing.map((item) => item.label).join(', ')}.`)
    const authority = sponsorOf(person)?.approvalAuthority ?? 'The Sponsor'
    evaluation.status = 'Released'
    evaluation.releasedOn = TODAY
    evaluation.releasedTo = authority
    log(evaluation, `Released to ${authority}.`)
    addHistory(person.id, `Evaluation ${cycleLabel(cycleOf(evaluation))} (version ${String(evaluation.version)}) released to ${authority}.`)
    pushNotification(person.seminaryId, 'Released', `${seminarianName(person)}'s evaluation was released to ${authority}.`, '/evaluations')
    if (person.hasAccount) pushNotification(person.seminaryId, 'Released', 'Your evaluation was released to your sponsor.', '/my-evaluations', `seminarian-${String(person.id)}`)
    writeAudit('Release', recordName(evaluation, person), `Released to ${authority}.`, 'Formation Decisions')
    return ok(null, `Sent To ${authority}.`)
  },

  createCorrection: (id: number) => {
    const found = access(id)
    if ('refused' in found) return found.refused
    const { evaluation, person, staff } = found
    if (!permissionsOf(staff, evaluation, person).canCorrect) return refuse(403, 'You Cannot Correct This Evaluation.')
    const correction: EvaluationRecord = {
      ...structuredClone(evaluation), id: nextId(db.evaluations), version: evaluation.version + 1, correctionOf: evaluation.id, status: 'Draft', votes: [], comments: [], reviewClosed: false,
      sentBackComments: null, recommendation: null, signatures: { formator: null, admin: null, seminarian: null }, seminarianResponse: null, refusedToSign: false, releasedOn: null, releasedTo: null,
      acknowledgedBy: null, acknowledgedOn: null, sponsorReply: null, dueDate: TODAY,
      activity: [{ at: nowStamp(), by: currentUserName(), text: `Correction of version ${String(evaluation.version)}. The sponsor sees both versions.` }],
    }
    db.evaluations.push(correction)
    log(evaluation, `Correction started as version ${String(correction.version)}.`)
    writeAudit('Create', recordName(evaluation, person), `Correction version ${String(correction.version)} created.`, 'Formation Decisions')
    return ok(correction.id, 'Correction Created. The Sponsor Sees Both Versions.')
  },
}
