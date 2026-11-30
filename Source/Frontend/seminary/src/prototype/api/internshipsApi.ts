import { currentSeminaryId, currentStaff, currentUserName, hasGroup, isAdmin, writeAudit } from '../access'
import { TODAY, nowStamp } from '../clock'
import { db, nextId } from '../db'
import { pushNotification, seminarianById, seminarianNameOf, sponsorOf } from '../derive'
import type { InternshipSite, Placement, PlacementStatus, SiteType, SupervisorChannel, SupervisorEvaluation } from '../model'
import { ok, refuse } from '../respond'
import { PASTORAL_SKILLS } from '../seedPhases'

//#region Contract
/** A row of the Internships list. */
export interface PlacementRow {
  id: number
  seminarianId: number
  seminarian: string
  siteName: string
  siteType: string
  supervisorName: string
  channel: SupervisorChannel
  term: string
  hoursLogged: number
  totalTarget: number
  status: PlacementStatus
}

/** One placement with what the signed-in person may do on it. */
export interface PlacementDetail extends Placement {
  seminarian: string
  sponsorName: string
  hoursLogged: number
  /** Admin with the Administration group: edit, simulate, review. A Formator only reads his own seminarians' placements. */
  canManage: boolean
}

export interface PlacementInput {
  seminarianId: number
  siteId: number
  supervisorName: string
  supervisorEmail: string
  supervisorPhone: string
  channel: SupervisorChannel
  term: string
  start: string
  end: string
  weeklyTarget: number
  totalTarget: number
  goals: string
}

export interface NewSiteInput {
  name: string
  type: SiteType
  address: string
}

export interface PlacementLookups {
  seminarians: { value: string; label: string }[]
  sites: InternshipSite[]
  /** The signed-in person may add and change placements (Admin with the Administration group). */
  canManage: boolean
}
//#endregion

//#region Rules
const canManage = () => isAdmin(currentStaff()) && hasGroup(currentStaff(), 'Administration')

/** The placements the signed-in staff member may see: an Admin all of the seminary, a Formator those of his own seminarians. */
function visible(): Placement[] {
  const staff = currentStaff()
  const seminaryId = currentSeminaryId()
  if (!staff) return []
  const ofSeminary = db.placements.filter((placement) => placement.seminaryId === seminaryId)
  if (isAdmin(staff)) return ofSeminary
  return ofSeminary.filter((placement) => seminarianById(placement.seminarianId)?.formatorId === staff.id)
}

const hoursOf = (placement: Placement) => placement.logs.reduce((sum, log) => sum + log.hours, 0)

const find = (id: number) => visible().find((placement) => placement.id === id)

const log = (placement: Placement, text: string) => { placement.activity.push({ at: nowStamp(), by: currentUserName(), text }) }

const evaluationOf = (placement: Placement, kind: SupervisorEvaluation['kind']) => placement.evaluations.find((item) => item.kind === kind)

const toRow = (placement: Placement): PlacementRow => ({
  id: placement.id, seminarianId: placement.seminarianId, seminarian: seminarianNameOf(placement.seminarianId), siteName: placement.siteName, siteType: placement.siteType,
  supervisorName: placement.supervisorName, channel: placement.channel, term: placement.term, hoursLogged: hoursOf(placement), totalTarget: placement.totalTarget, status: placement.status,
})

const toDetail = (placement: Placement): PlacementDetail => {
  const person = seminarianById(placement.seminarianId)
  return { ...placement, seminarian: seminarianNameOf(placement.seminarianId), sponsorName: person ? sponsorOf(person)?.name ?? '-' : '-', hoursLogged: hoursOf(placement), canManage: canManage() }
}

const blank = (kind: SupervisorEvaluation['kind'], supervisor: string): SupervisorEvaluation =>
  ({ kind, status: 'Not Sent', sentOn: null, submittedOn: null, ratings: {}, narrative: '', recommendation: '', supervisor, attachment: null })

/** The checks the API does before saving a placement (the form checks the same). */
function invalid(input: PlacementInput): string | null {
  if (!seminarianById(input.seminarianId)) return 'Seminarian Is Required.'
  if (!db.settings[currentSeminaryId()]?.sites.some((site) => site.id === input.siteId)) return 'Site Is Required.'
  if (input.end < input.start) return 'End Date Cannot Be Before The Start Date.'
  if (input.weeklyTarget <= 0 || input.totalTarget <= 0) return 'Hour Targets Must Be Greater Than Zero.'
  return null
}

/** The guard of an action that needs the Administration group and a placement in one of `statuses`. */
function managed(id: number, statuses: PlacementStatus[]): Placement | string {
  if (!canManage()) return 'You Need The Administration Group To Change Internships.'
  const placement = find(id)
  if (!placement) return 'No Record Found.'
  if (!statuses.includes(placement.status)) return `This Step Is Not Possible While The Placement Is ${placement.status}.`
  return placement
}
//#endregion

export const internshipsApi = {
  list: () => ok(visible().map(toRow).sort((a, b) => b.id - a.id)),

  get: (id: number) => {
    const placement = find(id)
    return placement ? ok(toDetail(placement)) : refuse(404, 'No Record Found.')
  },

  lookups: () => ok<PlacementLookups>({
    seminarians: db.seminarians.filter((person) => person.seminaryId === currentSeminaryId() && person.status === 'Active').map((person) => ({ value: String(person.id), label: seminarianNameOf(person.id) })),
    sites: db.settings[currentSeminaryId()]?.sites ?? [],
    canManage: canManage(),
  }),

  /** Adds a site from the placement drawer (it then appears in Settings > Internship Sites); the supervisor is filled in on the placement. */
  addSite: (input: NewSiteInput) => {
    if (!canManage()) return refuse(403, 'You Need The Administration Group To Change Internships.')
    const sites = db.settings[currentSeminaryId()]?.sites
    if (!sites) return refuse(404, 'No Record Found.')
    const site: InternshipSite = { id: nextId(sites), name: input.name, type: input.type, address: input.address, supervisorName: '', supervisorEmail: '', supervisorPhone: '', usesParishPortal: false, approvedForSponsorIds: [] }
    sites.push(site)
    writeAudit('Create', `Settings · Internship Sites · ${site.name}`, 'Site added from a new placement.', 'Administration')
    return ok(site.id, 'Saved Successfully.')
  },

  /** A new placement (Proposed; sent to the sponsor for site approval), or a change to a Proposed one. */
  save: (id: number | null, input: PlacementInput) => {
    if (!canManage()) return refuse(403, 'You Need The Administration Group To Change Internships.')
    const problem = invalid(input)
    if (problem) return refuse(400, problem)
    const site = db.settings[currentSeminaryId()]?.sites.find((item) => item.id === input.siteId)
    const fields = { ...input, siteName: site?.name ?? '', siteType: site?.type ?? 'Other' }
    if (id === null) {
      const placement: Placement = {
        ...fields, id: nextId(db.placements), seminaryId: currentSeminaryId(), status: 'Proposed', sponsorApproval: null, logs: [],
        evaluations: [blank('Mid-Point', input.supervisorName), blank('Final', input.supervisorName)], review: null, activity: [],
      }
      log(placement, 'Placement proposed; sent to the sponsor for site approval.')
      db.placements.push(placement)
      pushNotification(placement.seminaryId, 'Task', `${seminarianNameOf(placement.seminarianId)}: placement at ${placement.siteName} sent to the sponsor for site approval.`, '/internships')
      writeAudit('Create', `Placement · ${seminarianNameOf(placement.seminarianId)}`, `${placement.siteName}, ${placement.term}; sent to the sponsor for site approval.`, 'Administration')
      return ok(placement.id, 'Saved Successfully. Sent To The Sponsor For Site Approval.')
    }
    const placement = managed(id, ['Proposed'])
    if (typeof placement === 'string') return refuse(placement === 'No Record Found.' ? 404 : 400, placement)
    Object.assign(placement, fields)
    placement.evaluations.forEach((item) => { item.supervisor = input.supervisorName })
    log(placement, 'Placement details changed.')
    writeAudit('Edit', `Placement · ${seminarianNameOf(placement.seminarianId)}`, 'Placement details changed.', 'Administration')
    return ok(placement.id, 'Updated Successfully.')
  },

  /** Prototype: the sponsor approves the site in its own portal. */
  simulateSponsorApproved: (id: number) => {
    const placement = managed(id, ['Proposed'])
    if (typeof placement === 'string') return refuse(400, placement)
    const person = seminarianById(placement.seminarianId)
    const sponsor = person ? sponsorOf(person) : undefined
    placement.status = 'Sponsor Approved'
    placement.sponsorApproval = { by: `${sponsor?.vocationDirector ?? 'Vocation Director'} for the ${sponsor?.name ?? 'Sponsor'}`, on: TODAY }
    log(placement, `Site approved by the sponsor (${sponsor?.name ?? 'Sponsor'}).`)
    return ok(null, 'Site Approved By The Sponsor.')
  },

  start: (id: number) => {
    const placement = managed(id, ['Sponsor Approved'])
    if (typeof placement === 'string') return refuse(400, placement)
    placement.status = 'Running'
    log(placement, 'Placement started.')
    if (seminarianById(placement.seminarianId)?.hasAccount) {
      pushNotification(placement.seminaryId, 'Task', `Your placement at ${placement.siteName} has started. Log your hours each week.`, '/my-formation', `seminarian-${String(placement.seminarianId)}`)
    }
    writeAudit('Edit', `Placement · ${seminarianNameOf(placement.seminarianId)}`, 'Placement started.', 'Administration')
    return ok(null, 'Placement Started.')
  },

  /** Prototype: the supervisor confirms a weekly log (in the Parish Portal or through the e-mailed link). */
  simulateLogConfirmed: (id: number, logId: number) => {
    const placement = managed(id, ['Running', 'Final Submitted'])
    if (typeof placement === 'string') return refuse(400, placement)
    const entry = placement.logs.find((item) => item.id === logId)
    if (!entry) return refuse(404, 'No Record Found.')
    entry.confirmed = true
    log(placement, `Week ${String(entry.week)} confirmed by the supervisor.`)
    return ok(null, 'Confirmed By The Supervisor.')
  },

  /** Sends (again) the evaluation link or the Parish Portal request to the supervisor. */
  resendLink: (id: number, kind: SupervisorEvaluation['kind']) => {
    const placement = managed(id, ['Sponsor Approved', 'Running', 'Final Submitted'])
    if (typeof placement === 'string') return refuse(400, placement)
    const evaluation = evaluationOf(placement, kind)
    if (!evaluation) return refuse(404, 'No Record Found.')
    if (placement.channel === 'External Upload') return refuse(400, 'An External Evaluation Is Attached, Not Sent.')
    if (evaluation.status === 'Not Sent') {
      evaluation.status = 'Sent'
      evaluation.sentOn = TODAY
    }
    log(placement, `${kind} evaluation link sent to ${placement.supervisorName}.`)
    return ok(null, 'Link Sent To The Supervisor.')
  },

  /** Attaches an evaluation the supervisor sent outside the platform (CPE, external upload channel). A final one completes the placement. */
  attachExternal: (id: number, kind: SupervisorEvaluation['kind'], attachment: string) => {
    const placement = managed(id, ['Running', 'Final Submitted'])
    if (typeof placement === 'string') return refuse(400, placement)
    const evaluation = evaluationOf(placement, kind)
    if (!evaluation) return refuse(404, 'No Record Found.')
    Object.assign(evaluation, { status: 'Attached', attachment, submittedOn: TODAY, sentOn: evaluation.sentOn ?? TODAY })
    if (kind === 'Final') placement.status = 'Final Submitted'
    log(placement, `${kind} evaluation attached (${attachment}).`)
    writeAudit('Edit', `Placement · ${seminarianNameOf(placement.seminarianId)}`, `${kind} supervisor evaluation attached.`, 'Administration')
    return ok(null, 'Evaluation Attached.')
  },

  /** Prototype: the supervisor submits the evaluation (Parish Portal or e-mailed link). The final one moves the placement to Final Submitted. */
  simulateSupervisorSubmitted: (id: number, kind: SupervisorEvaluation['kind']) => {
    const placement = managed(id, ['Running'])
    if (typeof placement === 'string') return refuse(400, placement)
    const evaluation = evaluationOf(placement, kind)
    if (!evaluation) return refuse(404, 'No Record Found.')
    if (placement.channel === 'External Upload') return refuse(400, 'An External Evaluation Is Attached, Not Submitted Online.')
    Object.assign(evaluation, {
      status: 'Submitted', sentOn: evaluation.sentOn ?? TODAY, submittedOn: TODAY, ratings: Object.fromEntries(PASTORAL_SKILLS.map((skill, index) => [skill, 5 - (index % 2)])),
      narrative: 'Reliable and warm with the people he serves; prepares well and accepts feedback.', recommendation: 'Ready for more responsibility.',
    })
    if (kind === 'Final') placement.status = 'Final Submitted'
    log(placement, `${kind} evaluation submitted by ${placement.supervisorName}.`)
    if (kind === 'Final') pushNotification(placement.seminaryId, 'Task', `${seminarianNameOf(placement.seminarianId)}: the final supervisor evaluation from ${placement.siteName} waits for review.`, '/internships')
    return ok(null, `${kind} Evaluation Submitted By The Supervisor.`)
  },

  /** Admin review of the final evaluation; it can be attached to the annual evaluation (Pastoral dimension). */
  markReviewed: (id: number, comment: string, attachToEvaluation: boolean) => {
    const placement = managed(id, ['Final Submitted'])
    if (typeof placement === 'string') return refuse(400, placement)
    if (comment.trim() === '') return refuse(400, 'Comment Is Required.')
    placement.status = 'Reviewed'
    placement.review = { comment: comment.trim(), by: currentUserName(), on: TODAY, attachToEvaluation }
    log(placement, attachToEvaluation ? 'Reviewed; attached to the annual evaluation (Pastoral).' : 'Reviewed.')
    writeAudit('Edit', `Placement · ${seminarianNameOf(placement.seminarianId)}`, attachToEvaluation ? 'Final evaluation reviewed and attached to the annual evaluation.' : 'Final evaluation reviewed.', 'Administration')
    return ok(null, 'Marked As Reviewed.')
  },
}
