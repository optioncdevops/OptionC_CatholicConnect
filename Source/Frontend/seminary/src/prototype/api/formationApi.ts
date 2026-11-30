import { currentSeminaryId, currentStaff, hasGroup, isAdmin, writeAudit } from '../access'
import { TODAY } from '../clock'
import { db, nextId } from '../db'
import {
  addHistory, daysInStage, durationText, lastRecommendation, pendingProposalOf, prerequisitesOf, pushNotification, recordOf, seminarianById, seminarianNameOf, sponsorOf, staffNameOf,
} from '../derive'
import type { FormationStage, Seminarian, StageProposal } from '../model'
import { PPF_STAGES } from '../model'
import { ok, refuse } from '../respond'

//#region Contract
export interface FormationRow {
  id: number
  name: string
  sponsor: string
  stage: FormationStage
  yearLevel: string
  formatorId: number | null
  formator: string
  status: string
  onLeave: boolean
  timeInStage: string
  lastRecommendation: string | null
  pendingProposalId: number | null
  spiritualDirector: string | null
  /** The next PPF stage, or null (Vocational Synthesis, Minor Seminary pathway). */
  nextStage: FormationStage | null
  canPropose: boolean
  /** Why Propose Next Stage is closed (shown as the tooltip). */
  proposeReason: string
}

export interface ProposalRow extends StageProposal {
  seminarian: string
  sponsor: string
}

export interface FormationOption {
  value: string
  label: string
}

export interface FormationAnswer {
  rows: FormationRow[]
  proposals: ProposalRow[]
  /** The signed-in Admin holds Formation Decisions (approve, reject, assign, skip). */
  canDecide: boolean
  /** Any Admin (year levels, spiritual director). */
  isAdmin: boolean
  formators: FormationOption[]
  staff: FormationOption[]
  yearLevels: (FormationOption & { stage: FormationStage; order: number })[]
}

export interface ProposalCheck {
  label: string
  ok: boolean
  detail: string
}

export interface ProposeInput {
  seminarianId: number
  toStage: FormationStage
  yearLevel: string
  effectiveDate: string
  note: string
}

export interface SpiritualDirectorInput {
  name: string
  staffId: number | null
  start: string
  end: string | null
}

export interface SkipInput {
  seminarianId: number
  toStage: FormationStage
  yearLevel: string
  effectiveDate: string
  reason: string
  sponsorApproval: boolean
}

export interface YearLevelChange {
  seminarianId: number
  yearLevel: string
}
//#endregion

//#region Rules
const ADVANCING = ['Advance', 'Advance With Conditions']

const nextStageOf = (stage: FormationStage): FormationStage | null => {
  const index = PPF_STAGES.indexOf(stage)
  return index >= 0 && index < PPF_STAGES.length - 1 ? PPF_STAGES[index + 1] ?? null : null
}

/** The seminarians the signed-in staff member sees here: an Admin all in formation, a Formator his own. */
function visible(): Seminarian[] {
  const staff = currentStaff()
  const inFormation = db.seminarians.filter((person) => person.seminaryId === currentSeminaryId() && (person.status === 'Active' || person.status === 'On Leave'))
  if (isAdmin(staff)) return inFormation
  return inFormation.filter((person) => person.formatorId === staff?.id)
}

const canProposeFor = (person: Seminarian) => {
  const staff = currentStaff()
  return isAdmin(staff) || (staff?.roles.includes('Formator') === true && person.formatorId === staff.id)
}

/** The checks of a move: an advancing released evaluation, the theology prerequisites before Configuration, the diaconate before Vocational Synthesis. */
function checksFor(person: Seminarian, toStage: FormationStage): ProposalCheck[] {
  const recommendation = lastRecommendation(person.id)
  const checks: ProposalCheck[] = [{ label: 'Released Evaluation Recommends Advance', ok: recommendation !== null && ADVANCING.includes(recommendation), detail: recommendation ?? 'No released evaluation.' }]
  if (toStage === 'Configuration') {
    const prerequisites = prerequisitesOf(person.id)
    checks.push({ label: 'Philosophy Credit Hours', ok: prerequisites.philosophy.ok, detail: `${String(prerequisites.philosophy.have)} / ${String(prerequisites.philosophy.need)}` })
    checks.push({ label: 'Undergraduate Theology Credit Hours', ok: prerequisites.theology.ok, detail: `${String(prerequisites.theology.have)} / ${String(prerequisites.theology.need)}` })
  }
  if (toStage === 'Vocational Synthesis') {
    const diaconate = recordOf(person.id)?.milestones.Diaconate ?? null
    checks.push({ label: 'Diaconate Ordination Recorded', ok: diaconate !== null, detail: diaconate ?? 'Not recorded (Milestones).' })
  }
  return checks
}

function proposeState(person: Seminarian): { canPropose: boolean; reason: string } {
  if (!canProposeFor(person)) return { canPropose: false, reason: 'Only His Formator Or An Admin Proposes.' }
  if (person.status !== 'Active') return { canPropose: false, reason: 'He Is On Leave.' }
  if (!nextStageOf(person.stage)) return { canPropose: false, reason: person.stage === 'Vocational Synthesis' ? 'Priestly Ordination Closes This Stage (Milestones).' : 'The Minor Seminary Pathway Ends With A Transition.' }
  if (pendingProposalOf(person.id)) return { canPropose: false, reason: 'A Proposal Is Already Pending.' }
  const recommendation = lastRecommendation(person.id)
  if (!recommendation || !ADVANCING.includes(recommendation)) return { canPropose: false, reason: 'Needs A Released Evaluation Recommending Advance.' }
  return { canPropose: true, reason: '' }
}

/** Moves him to a new stage on `date`: closes the open stage entry and opens the new one. */
function moveStage(person: Seminarian, toStage: FormationStage, yearLevel: string, date: string) {
  const record = recordOf(person.id)
  const current = record?.stageHistory.at(-1)
  if (current && current.end === null) current.end = date
  record?.stageHistory.push({ stage: toStage, yearLevel, start: date, end: null, pausedDays: 0 })
  person.stage = toStage
  person.yearLevel = yearLevel
}

const requireDecisions = () => (hasGroup(currentStaff(), 'Formation Decisions') ? null : refuse(403, 'You Need The Formation Decisions Group For This Action.'))
const requireAdmin = () => (isAdmin(currentStaff()) ? null : refuse(403, 'Only An Admin Can Do This.'))

const findVisible = (id: number) => visible().find((person) => person.id === id)
//#endregion

export const formationApi = {
  get: () => {
    const staff = currentStaff()
    if (!staff) return refuse(403, 'Formation Is For Staff.')
    const seminaryId = currentSeminaryId()
    const people = visible()
    const ids = new Set(people.map((person) => person.id))
    const rows = people.map((person): FormationRow => {
      const state = proposeState(person)
      return {
        id: person.id, name: seminarianNameOf(person.id), sponsor: sponsorOf(person)?.name ?? '-', stage: person.stage, yearLevel: person.yearLevel, formatorId: person.formatorId,
        formator: person.formatorId ? staffNameOf(person.formatorId) : '-', status: person.status, onLeave: person.status === 'On Leave', timeInStage: durationText(daysInStage(person.id)),
        lastRecommendation: lastRecommendation(person.id), pendingProposalId: pendingProposalOf(person.id)?.id ?? null, spiritualDirector: person.spiritualDirector,
        nextStage: nextStageOf(person.stage), canPropose: state.canPropose, proposeReason: state.reason,
      }
    }).sort((a, b) => a.name.localeCompare(b.name))
    const proposals = db.proposals.filter((proposal) => proposal.seminaryId === seminaryId && proposal.status === 'Pending' && ids.has(proposal.seminarianId))
      .map((proposal): ProposalRow => {
        const person = seminarianById(proposal.seminarianId)
        return { ...proposal, seminarian: seminarianNameOf(proposal.seminarianId), sponsor: person ? sponsorOf(person)?.name ?? '-' : '-' }
      })
    const ofSeminary = db.staff.filter((member) => member.seminaryIds.includes(seminaryId) && (member.endDate === null || member.endDate >= TODAY) && member.startDate <= TODAY)
    return ok<FormationAnswer>({
      rows, proposals, canDecide: hasGroup(staff, 'Formation Decisions'), isAdmin: isAdmin(staff),
      formators: ofSeminary.filter((member) => member.roles.includes('Formator')).map((member) => ({ value: String(member.id), label: staffNameOf(member.id) })),
      staff: ofSeminary.filter((member) => member.roles.length > 0).map((member) => ({ value: String(member.id), label: staffNameOf(member.id) })),
      yearLevels: (db.settings[seminaryId]?.yearLevels ?? []).map((level) => ({ value: level.name, label: level.name, stage: level.stage, order: level.order })),
    })
  },

  checks: (seminarianId: number, toStage: FormationStage) => {
    const person = findVisible(seminarianId)
    return person ? ok(checksFor(person, toStage)) : refuse(404, 'No Record Found.')
  },

  propose: (input: ProposeInput) => {
    const person = findVisible(input.seminarianId)
    const staff = currentStaff()
    if (!person || !staff) return refuse(404, 'No Record Found.')
    const state = proposeState(person)
    if (!state.canPropose) return refuse(400, state.reason)
    if (checksFor(person, input.toStage).some((item) => !item.ok)) return refuse(400, 'A Required Check Is Not Met.')
    const proposal: StageProposal = {
      id: nextId(db.proposals), seminaryId: person.seminaryId, seminarianId: person.id, fromStage: person.stage, toStage: input.toStage, yearLevel: input.yearLevel, effectiveDate: input.effectiveDate,
      note: input.note, proposedBy: staffNameOf(staff.id), proposedById: staff.id, proposedOn: TODAY, status: 'Pending', decidedBy: null, decidedOn: null, reason: null, skip: false, sponsorApproval: false,
    }
    db.proposals.push(proposal)
    addHistory(person.id, `Next stage proposed: ${input.toStage} (${input.yearLevel}) from ${input.effectiveDate}.`)
    writeAudit('Create', `Formation · ${seminarianNameOf(person.id)}`, `Proposed next stage: ${input.toStage}.`)
    pushNotification(person.seminaryId, 'Task', `Stage proposal for ${seminarianNameOf(person.id)} waits for approval (${input.toStage}).`, '/formation')
    return ok(proposal.id, 'Proposal Sent For Approval.')
  },

  approve: (id: number) => {
    const refused = requireDecisions()
    if (refused) return refused
    const proposal = db.proposals.find((item) => item.id === id && item.status === 'Pending')
    const person = proposal ? seminarianById(proposal.seminarianId) : undefined
    if (!proposal || !person) return refuse(404, 'No Record Found.')
    moveStage(person, proposal.toStage, proposal.yearLevel, proposal.effectiveDate)
    Object.assign(proposal, { status: 'Approved', decidedBy: staffNameOf(currentStaff()?.id), decidedOn: TODAY })
    addHistory(person.id, `Stage approved: ${proposal.toStage} (${proposal.yearLevel}) from ${proposal.effectiveDate}.`)
    writeAudit('Edit', `Formation · ${seminarianNameOf(person.id)}`, `Approved: ${proposal.fromStage} to ${proposal.toStage}.`, 'Formation Decisions')
    pushNotification(person.seminaryId, 'Status', `${seminarianNameOf(person.id)} moved to ${proposal.toStage}.`, '/formation')
    return ok(null, 'Approved. The Sponsor Can Now See The New Stage.')
  },

  reject: (id: number, reason: string) => {
    const refused = requireDecisions()
    if (refused) return refused
    const proposal = db.proposals.find((item) => item.id === id && item.status === 'Pending')
    if (!proposal) return refuse(404, 'No Record Found.')
    Object.assign(proposal, { status: 'Rejected', decidedBy: staffNameOf(currentStaff()?.id), decidedOn: TODAY, reason })
    addHistory(proposal.seminarianId, `Stage proposal rejected: ${reason}`)
    writeAudit('Edit', `Formation · ${seminarianNameOf(proposal.seminarianId)}`, 'Stage proposal rejected with a reason.', 'Formation Decisions')
    return ok(null, 'Proposal Rejected.')
  },

  assignFormator: (seminarianIds: number[], formatorId: number) => {
    const refused = requireDecisions()
    if (refused) return refused
    const formator = db.staff.find((member) => member.id === formatorId && member.roles.includes('Formator'))
    if (!formator) return refuse(400, 'Choose A Staff Member With The Formator Role.')
    seminarianIds.forEach((id) => {
      const person = findVisible(id)
      if (!person) return
      person.formatorId = formatorId
      addHistory(id, `Formator set to ${staffNameOf(formatorId)}.`)
    })
    writeAudit('Edit', 'Formation · Formators', `${String(seminarianIds.length)} seminarian(s) assigned to ${staffNameOf(formatorId)}.`, 'Formation Decisions')
    return ok(null, 'Formator Assigned.')
  },

  recordSpiritualDirector: (seminarianId: number, input: SpiritualDirectorInput) => {
    const refused = requireAdmin()
    if (refused) return refused
    const person = findVisible(seminarianId)
    const record = recordOf(seminarianId)
    if (!person || !record) return refuse(404, 'No Record Found.')
    person.spiritualDirector = input.staffId ? staffNameOf(input.staffId) : input.name
    person.spiritualDirectorStaffId = input.staffId
    record.spiritualDirectorStart = input.start
    record.spiritualDirectorEnd = input.end
    addHistory(seminarianId, `Spiritual director recorded: ${person.spiritualDirector} (name and dates only).`)
    writeAudit('Edit', `Formation · ${seminarianNameOf(seminarianId)}`, input.staffId ? 'Spiritual director recorded (a staff member, now excluded from his evaluations and votes).' : 'Spiritual director recorded.')
    return ok(null, 'Saved Successfully.')
  },

  setYearLevels: (changes: YearLevelChange[]) => {
    const refused = requireAdmin()
    if (refused) return refused
    changes.forEach((change) => {
      const person = findVisible(change.seminarianId)
      if (!person || person.yearLevel === change.yearLevel) return
      addHistory(person.id, `Year level changed from ${person.yearLevel} to ${change.yearLevel}.`)
      person.yearLevel = change.yearLevel
    })
    writeAudit('Edit', 'Formation · Year Levels', `${String(changes.length)} year level(s) saved.`)
    return ok(null, 'Saved Successfully.')
  },

  skipStage: (input: SkipInput) => {
    const refused = requireDecisions()
    if (refused) return refused
    if (!input.sponsorApproval || input.reason.trim() === '') return refuse(400, 'A Reason And The Sponsor Approval Are Required.')
    const person = findVisible(input.seminarianId)
    const staff = currentStaff()
    if (!person || !staff) return refuse(404, 'No Record Found.')
    db.proposals.push({
      id: nextId(db.proposals), seminaryId: person.seminaryId, seminarianId: person.id, fromStage: person.stage, toStage: input.toStage, yearLevel: input.yearLevel, effectiveDate: input.effectiveDate,
      note: input.reason, proposedBy: staffNameOf(staff.id), proposedById: staff.id, proposedOn: TODAY, status: 'Approved', decidedBy: staffNameOf(staff.id), decidedOn: TODAY, reason: null, skip: true, sponsorApproval: true,
    })
    const from = person.stage
    moveStage(person, input.toStage, input.yearLevel, input.effectiveDate)
    addHistory(person.id, `Moved from ${from} to ${input.toStage} out of order (sponsor approved): ${input.reason}`)
    writeAudit('Edit', `Formation · ${seminarianNameOf(person.id)}`, `Stage changed out of order: ${from} to ${input.toStage}; sponsor approval received.`, 'Formation Decisions')
    pushNotification(person.seminaryId, 'Status', `${seminarianNameOf(person.id)} moved to ${input.toStage}.`, '/formation')
    return ok(null, 'Saved. The Sponsor Can Now See The New Stage.')
  },
}
