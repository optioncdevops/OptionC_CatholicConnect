import { currentSeminaryId, currentStaff, currentUserName, hasGroup, staffName, writeAudit } from '../access'
import { TODAY, nowStamp } from '../clock'
import { db } from '../db'
import {
  addHistory, isSpiritualDirectorOf, milestoneChecks, pushNotification, recordOf, seminarianById, seminarianNameOf, sponsorOf, type MilestoneCheck,
} from '../derive'
import type { MilestoneName, MilestoneVote, Petition, PetitionStatus, SponsorType } from '../model'
import { ok, refuse } from '../respond'

//#region Contract
export interface PetitionRow {
  id: number
  seminarianId: number
  seminarian: string
  sponsor: string
  sponsorType: SponsorType
  milestone: MilestoneName
  petitionDate: string
  year: string
  checksPassed: number
  checksTotal: number
  checksFailed: boolean
  votes: number
  voters: number
  status: PetitionStatus
  decision: string | null
  ceremonyDate: string | null
}

export interface PetitionDetail extends Petition {
  seminarian: string
  sponsor: string
  sponsorType: SponsorType
  /** The Bishop (diocesan) or Provincial (religious) who decides. */
  approvalAuthority: string
  checks: MilestoneCheck[]
  voters: number
  /** The signed-in Admin holds Formation Decisions. */
  canDecide: boolean
  /** The signed-in person is a Formator or Faculty member who may vote now. */
  canVote: boolean
  /** Why the signed-in person cannot vote (spiritual director, voting closed), or null. */
  voteBlockedReason: string | null
  /** The vote of the signed-in person, if any. */
  myVote: Petition['votes'][number] | null
  /** True when the signed-in person is recorded as the seminarian's spiritual director. */
  excludedAsDirector: boolean
}

export interface DecisionInput {
  result: 'Called' | 'Deferred' | 'Not Called'
  on: string
  note: string
}

export interface CeremonyInput {
  date: string
  place: string
  minister: string
  otherBishop: boolean
  dimissorialIssuedBy: string
  dimissorialDate: string
  dimissorialFile: string
}
//#endregion

//#region Rules
const ofSeminary = () => db.petitions.filter((petition) => petition.seminaryId === currentSeminaryId())
const find = (id: number) => ofSeminary().find((petition) => petition.id === id)

/** The staff who vote on a petition: active Formators and Faculty of the seminary, without his spiritual director. */
const votersOf = (petition: Petition) => db.staff.filter((member) => member.seminaryIds.includes(petition.seminaryId) && (member.roles.includes('Formator') || member.roles.includes('Faculty'))
  && member.startDate <= TODAY && (member.endDate === null || member.endDate >= TODAY) && !isSpiritualDirectorOf(member.id, petition.seminarianId)).length

const log = (petition: Petition, text: string) => { petition.activity.push({ at: nowStamp(), by: currentUserName(), text }) }

const sponsorType = (petition: Petition): SponsorType => {
  const person = seminarianById(petition.seminarianId)
  return (person ? sponsorOf(person)?.type : undefined) ?? 'Diocesan'
}

const toRow = (petition: Petition): PetitionRow => {
  const person = seminarianById(petition.seminarianId)
  const checks = milestoneChecks(petition).filter((item) => item.state !== 'na')
  return {
    id: petition.id, seminarianId: petition.seminarianId, seminarian: seminarianNameOf(petition.seminarianId), sponsor: (person ? sponsorOf(person)?.name : undefined) ?? '-', sponsorType: sponsorType(petition),
    milestone: petition.milestone, petitionDate: petition.petitionDate, year: petition.petitionDate.slice(0, 4), checksPassed: checks.filter((item) => item.state === 'pass').length, checksTotal: checks.length,
    checksFailed: checks.some((item) => item.state === 'fail'), votes: petition.votes.length, voters: votersOf(petition), status: petition.status, decision: petition.decision?.result ?? null, ceremonyDate: petition.ceremony?.date ?? null,
  }
}

const toDetail = (petition: Petition): PetitionDetail => {
  const person = seminarianById(petition.seminarianId)
  const sponsor = person ? sponsorOf(person) : undefined
  const staff = currentStaff()
  const excluded = isSpiritualDirectorOf(staff?.id, petition.seminarianId)
  const voter = staff !== undefined && (staff.roles.includes('Formator') || staff.roles.includes('Faculty'))
  const voteBlockedReason = !voter ? null : excluded ? 'Excluded: recorded as his spiritual director.' : !petition.votingOpen ? 'Voting is not open.' : null
  return {
    ...petition, seminarian: seminarianNameOf(petition.seminarianId), sponsor: sponsor?.name ?? '-', sponsorType: sponsor?.type ?? 'Diocesan', approvalAuthority: sponsor?.approvalAuthority ?? '-',
    checks: milestoneChecks(petition), voters: votersOf(petition), canDecide: hasGroup(staff, 'Formation Decisions'), canVote: voter && voteBlockedReason === null, voteBlockedReason,
    myVote: petition.votes.find((item) => item.staffId === staff?.id) ?? null, excludedAsDirector: excluded,
  }
}

/** Finds the petition and checks the Formation Decisions group; answers the refusal when one applies. */
function decidable(id: number) {
  const petition = find(id)
  if (!petition) return { refused: refuse(404, 'No Record Found.') }
  if (!hasGroup(currentStaff(), 'Formation Decisions')) return { refused: refuse(403, 'You Need The Formation Decisions Group For This Step.') }
  return { petition }
}

const record = (petition: Petition, text: string, notification: string) => {
  log(petition, text)
  addHistory(petition.seminarianId, `${petition.milestone}: ${text}`)
  writeAudit('Edit', `Milestone · ${seminarianNameOf(petition.seminarianId)} · ${petition.milestone}`, text, 'Formation Decisions')
  pushNotification(petition.seminaryId, 'Milestone', notification, '/milestones')
}
//#endregion

export const milestonesApi = {
  list: () => ok(ofSeminary().map(toRow).sort((a, b) => b.petitionDate.localeCompare(a.petitionDate))),

  get: (id: number) => {
    const petition = find(id)
    return petition ? ok(toDetail(petition)) : refuse(404, 'No Record Found.')
  },

  setDocument: (id: number, key: string, received: boolean) => {
    const { petition, refused } = decidable(id)
    if (!petition) return refused
    const item = petition.documents.find((entry) => entry.key === key)
    if (!item) return refuse(404, 'No Record Found.')
    if (['Called', 'Received', 'Not Called'].includes(petition.status)) return refuse(400, 'This Petition Is Decided.')
    item.received = received
    log(petition, `${item.label}: ${received ? 'received' : 'not received'}.`)
    return ok(null, 'Updated Successfully.')
  },

  setVoting: (id: number, open: boolean) => {
    const { petition, refused } = decidable(id)
    if (!petition) return refused
    if (open && !['Petitioned', 'Voting'].includes(petition.status)) return refuse(400, 'Voting Can Only Open Before The Petition Is Sent To The Sponsor.')
    petition.votingOpen = open
    if (open) petition.status = 'Voting'
    record(petition, open ? 'Voting opened.' : 'Voting closed.', `${seminarianNameOf(petition.seminarianId)}: ${petition.milestone} voting ${open ? 'opened' : 'closed'}.`)
    return ok(null, open ? 'Voting Opened.' : 'Voting Closed.')
  },

  vote: (id: number, vote: MilestoneVote, comment: string) => {
    const petition = find(id)
    const staff = currentStaff()
    if (!petition || !staff) return refuse(404, 'No Record Found.')
    if (isSpiritualDirectorOf(staff.id, petition.seminarianId)) {
      writeAudit('Refused Request', `Milestone · ${seminarianNameOf(petition.seminarianId)} · ${petition.milestone}`, 'Refused: spiritual director attempted to vote.')
      return refuse(403, 'You Are Recorded As His Spiritual Director And Cannot Vote.')
    }
    if (!staff.roles.includes('Formator') && !staff.roles.includes('Faculty')) return refuse(403, 'Only Formators And Faculty Vote.')
    if (!petition.votingOpen) return refuse(400, 'Voting Is Not Open.')
    const name = staffName(staff)
    const existing = petition.votes.find((item) => item.staffId === staff.id)
    if (existing) Object.assign(existing, { vote, comment, at: nowStamp() })
    else petition.votes.push({ staffId: staff.id, name, vote, comment, at: nowStamp() })
    log(petition, `${name} voted ${vote}.`)
    return ok(null, existing ? 'Vote Updated Successfully.' : 'Vote Saved Successfully.')
  },

  /** Recommends and sends to the sponsor: blocked while any canonical check fails. */
  sendToSponsor: (id: number, recommendation: string) => {
    const { petition, refused } = decidable(id)
    if (!petition) return refused
    if (!['Petitioned', 'Voting'].includes(petition.status)) return refuse(400, 'This Petition Was Already Sent To The Sponsor.')
    const failing = milestoneChecks(petition).filter((item) => item.state === 'fail')
    if (failing.length > 0) return refuse(400, `Cannot Send To The Sponsor. Missing: ${failing.map((item) => item.label).join(', ')}.`)
    const authority = toDetail(petition).approvalAuthority
    petition.recommendation = recommendation
    petition.votingOpen = false
    petition.status = 'Sent To Sponsor'
    petition.sentOn = TODAY
    record(petition, `Recommended and sent to ${authority}.`, `${seminarianNameOf(petition.seminarianId)}: ${petition.milestone} petition sent to the sponsor.`)
    return ok(null, `Sent To ${authority}.`)
  },

  /** Records the decision the sponsor made in its own portal. */
  recordDecision: (id: number, input: DecisionInput) => {
    const { petition, refused } = decidable(id)
    if (!petition) return refused
    if (petition.status !== 'Sent To Sponsor') return refuse(400, 'A Decision Is Recorded After The Petition Is Sent To The Sponsor.')
    const authority = toDetail(petition).approvalAuthority
    petition.decision = { result: input.result, by: authority, on: input.on, note: input.note }
    petition.status = input.result
    record(petition, `Decision: ${input.result} by ${authority}.`, `${seminarianNameOf(petition.seminarianId)}: ${petition.milestone} decision recorded (${input.result}).`)
    if (input.result === 'Called') pushNotification(petition.seminaryId, 'Milestone', `You are called to ${petition.milestone}.`, '/my-formation', `seminarian-${String(petition.seminarianId)}`)
    return ok(null, 'Decision Recorded Successfully.')
  },

  /** Records the ceremony of a called petition: the milestone is received on his record. */
  recordCeremony: (id: number, input: CeremonyInput) => {
    const { petition, refused } = decidable(id)
    if (!petition) return refused
    if (petition.status !== 'Called') return refuse(400, 'A Ceremony Is Recorded Only After The Sponsor Called Him.')
    const religious = sponsorType(petition) === 'Religious'
    const needsDimissorial = (petition.milestone === 'Diaconate' || petition.milestone === 'Priesthood') && (religious || input.otherBishop)
    if (needsDimissorial && (!input.dimissorialIssuedBy || !input.dimissorialDate || !input.dimissorialFile)) return refuse(400, 'A Dimissorial Letter Is Required For This Ordination.')
    petition.ceremony = {
      date: input.date, place: input.place, minister: input.minister,
      dimissorial: needsDimissorial ? { issuedBy: input.dimissorialIssuedBy, date: input.dimissorialDate, file: input.dimissorialFile } : null,
    }
    petition.status = 'Received'
    const seminarianRecord = recordOf(petition.seminarianId)
    if (seminarianRecord) {
      seminarianRecord.milestones[petition.milestone] = input.date
      if (petition.milestone === 'Diaconate' && !religious) seminarianRecord.celibacyPromise = true
      if (petition.milestone === 'Priesthood') {
        const last = seminarianRecord.stageHistory.at(-1)
        if (last && last.end === null) last.end = input.date
      }
    }
    if (petition.milestone === 'Priesthood') {
      const person = seminarianById(petition.seminarianId)
      if (person) person.status = 'Ordained/Closed'
    }
    record(petition, `${petition.milestone} received on ${input.date} at ${input.place} (${input.minister}).`, `${seminarianNameOf(petition.seminarianId)}: ${petition.milestone} received.`)
    return ok(null, 'Ceremony Recorded Successfully.')
  },
}
