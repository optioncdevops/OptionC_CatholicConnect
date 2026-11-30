import { currentSeminaryId, currentStaff, currentUserName, hasGroup, staffName, writeAudit } from '../access'
import { ageOn, nowStamp, TODAY } from '../clock'
import { db, nextId } from '../db'
import type {
  Application, ApplicationSource, ApplicationStatus, ChecklistItem, ChecklistStatus, EducationRow, FormationPath, FormationStage, Guardian, Seminarian, SponsorType,
} from '../model'
import { ok, refuse } from '../respond'
import { pushNotification } from '../derive'
import { buildChecklist } from '../seedChecklist'
import { recordFor } from '../seedPhases'

//#region Contract
export interface ApplicationRow {
  id: number
  code: string
  applicant: string
  sponsor: string
  sponsorType: SponsorType
  path: FormationPath
  startYear: string
  source: ApplicationSource
  /** "Sent From Diocese Of Toledo" or "Paper Application". */
  sourceLabel: string
  receivedOn: string
  missingCount: number
  status: ApplicationStatus
}

export interface ApplicationDetail extends Application {
  applicant: string
  sponsorName: string
  sponsorType: SponsorType
  approvalAuthority: string
  age: number
  isMinor: boolean
  /** The signed-in Admin holds Formation Decisions (Accept and Return). */
  canDecide: boolean
  /** The signed-in user holds the Confidential Documents right (the psychological report). */
  canSeeRestricted: boolean
}

export interface ApplicationInput {
  firstName: string
  lastName: string
  dateOfBirth: string
  email: string
  phone: string
  address: string
  city: string
  state: string
  parish: string
  sponsorId: number
  sponsorContact: string
  path: FormationPath
  startYear: string
  education: EducationRow[]
  priorFormation: string
  startingStageOther: boolean
  startingStageReason: string
  guardian: Guardian | null
}

/** A person already known with the same name and date of birth, or the same e-mail. */
export interface DuplicateMatch {
  key: string
  kind: 'Seminarian' | 'Application'
  name: string
  dateOfBirth: string
  email: string
  detail: string
}

export interface ChecklistChange {
  status?: ChecklistStatus
  fileName?: string | null
  note?: string | null
}

export interface AcceptInput {
  startDate: string
  stage: FormationStage
  yearLevel: string
  formatorId: number | null
}

export interface Option {
  value: string
  label: string
}

export interface AdmissionLookups {
  sponsors: (Option & { type: SponsorType; contact: string })[]
  formators: Option[]
  yearLevels: (Option & { stage: FormationStage })[]
}
//#endregion

//#region Rules
const sponsorOf = (id: number) => db.sponsors.find((sponsor) => sponsor.id === id)
const nameOf = (person: { firstName: string; lastName: string }) => `${person.firstName} ${person.lastName}`
const missingOf = (checklist: ChecklistItem[]) => checklist.filter((item) => item.required && item.status === 'Missing').length

/** Any required item missing: Missing Items; every required item received or waived: Ready. An accepted or returned file keeps its status. */
const statusAfterChange = (application: Application): ApplicationStatus =>
  application.status === 'Accepted' || application.status === 'Returned' ? application.status : missingOf(application.checklist) > 0 ? 'Missing Items' : 'Ready'

const ofSeminary = () => db.applications.filter((application) => application.seminaryId === currentSeminaryId())

const find = (id: number) => ofSeminary().find((application) => application.id === id)

const log = (application: Application, text: string) => { application.activity.push({ at: nowStamp(), by: currentUserName(), text }) }

const toRow = (application: Application): ApplicationRow => {
  const sponsor = sponsorOf(application.sponsorId)
  return {
    id: application.id, code: application.code, applicant: nameOf(application), sponsor: sponsor?.name ?? '-', sponsorType: sponsor?.type ?? 'Diocesan', path: application.path, startYear: application.startYear,
    source: application.source, sourceLabel: application.source === 'Sent From Sponsor' ? `Sent From ${sponsor?.name ?? 'Sponsor'}` : 'Paper Application',
    receivedOn: application.receivedOn, missingCount: missingOf(application.checklist), status: application.status,
  }
}

const toDetail = (application: Application): ApplicationDetail => {
  const sponsor = sponsorOf(application.sponsorId)
  const staff = currentStaff()
  const age = ageOn(application.dateOfBirth)
  return {
    ...application, applicant: nameOf(application), sponsorName: sponsor?.name ?? '-', sponsorType: sponsor?.type ?? 'Diocesan', approvalAuthority: sponsor?.approvalAuthority ?? '-',
    age, isMinor: age < 18, canDecide: hasGroup(staff, 'Formation Decisions'), canSeeRestricted: staff?.confidential ?? false,
  }
}
//#endregion

export const admissionsApi = {
  list: () => ok(ofSeminary().map(toRow).sort((a, b) => b.receivedOn.localeCompare(a.receivedOn))),

  get: (id: number) => {
    const application = find(id)
    return application ? ok(toDetail(application)) : refuse(404, 'No Record Found.')
  },

  lookups: () => {
    const levels = db.settings[currentSeminaryId()]?.yearLevels ?? []
    return ok<AdmissionLookups>({
      sponsors: db.sponsors.map((sponsor) => ({ value: String(sponsor.id), label: sponsor.name, type: sponsor.type, contact: sponsor.vocationDirector })),
      formators: db.staff.filter((member) => member.roles.includes('Formator') && member.seminaryIds.includes(currentSeminaryId()) && (member.endDate === null || member.endDate >= TODAY))
        .map((member) => ({ value: String(member.id), label: staffName(member) })),
      yearLevels: levels.map((level) => ({ value: level.name, label: level.name, stage: level.stage })),
    })
  },

  /** The people already known with the same name and date of birth, or the same e-mail (checked before a paper application is saved). */
  findDuplicates: (input: Pick<ApplicationInput, 'firstName' | 'lastName' | 'dateOfBirth' | 'email'>) => {
    const same = (person: { firstName: string; lastName: string; dateOfBirth: string; email: string }) =>
      (person.firstName.toLowerCase() === input.firstName.trim().toLowerCase() && person.lastName.toLowerCase() === input.lastName.trim().toLowerCase() && person.dateOfBirth === input.dateOfBirth)
      || person.email.toLowerCase() === input.email.trim().toLowerCase()
    const matches: DuplicateMatch[] = [
      ...db.seminarians.filter(same).map((person: Seminarian): DuplicateMatch => ({ key: `seminarian-${String(person.id)}`, kind: 'Seminarian', name: nameOf(person), dateOfBirth: person.dateOfBirth, email: person.email, detail: `${person.stage} · ${person.status}` })),
      ...db.applications.filter(same).map((application): DuplicateMatch => ({ key: `application-${String(application.id)}`, kind: 'Application', name: nameOf(application), dateOfBirth: application.dateOfBirth, email: application.email, detail: `${application.code} · ${application.status}` })),
    ]
    return ok(matches)
  },

  /** Adds a paper application; `linkedTo` names the existing record the person chose on "Possible Existing Record". */
  create: (input: ApplicationInput, linkedTo: DuplicateMatch | null) => {
    const id = nextId(db.applications)
    const application: Application = {
      ...input, id, seminaryId: currentSeminaryId(), code: `APP-2027-${String(id).padStart(4, '0')}`, source: 'Paper Application', receivedOn: TODAY, status: 'New',
      checklist: buildChecklist([], true), activity: [], returnReason: null, seminarianId: null, guardian: ageOn(input.dateOfBirth) < 18 ? input.guardian : null,
    }
    log(application, linkedTo ? `Paper application added and linked to the existing record (${linkedTo.kind}: ${linkedTo.detail}).` : 'Paper application added.')
    if (application.guardian) log(application, 'Under 18: parent or guardian recorded and informed (Safe Environment).')
    db.applications.push(application)
    writeAudit('Create', `Application ${application.code}`, `Paper application of ${nameOf(application)} added.`)
    return ok(id, 'Saved Successfully.')
  },

  /** Marks a checklist item received, missing or waived, or sets its file name or note; the status of the application follows the checklist. */
  updateChecklist: (id: number, key: string, change: ChecklistChange) => {
    const application = find(id)
    const item = application?.checklist.find((entry) => entry.key === key)
    if (!application || !item) return refuse(404, 'No Record Found.')
    if (item.restricted && !currentStaff()?.confidential) {
      writeAudit('Refused Request', `Application ${application.code}`, `Refused: ${item.label} needs the Confidential Documents right.`)
      return refuse(403, 'This Document Requires The Confidential Documents Right.')
    }
    if (application.status === 'Accepted' || application.status === 'Returned') return refuse(400, 'This Application Is Closed.')
    Object.assign(item, change)
    if (change.fileName) item.status = 'Received'
    application.status = statusAfterChange(application)
    log(application, change.note !== undefined ? `Note on ${item.label}: ${change.note ?? ''}` : `${item.label}: ${item.status}${item.fileName ? ` (${item.fileName})` : ''}.`)
    writeAudit('Edit', `Application ${application.code}`, `${item.label} set to ${item.status}.`)
    return ok(application.status, 'Updated Successfully.')
  },

  /** Opens a document (prototype: nothing is downloaded). The psychological report needs the Confidential Documents right and every view is logged. */
  openDocument: (id: number, key: string) => {
    const application = find(id)
    const item = application?.checklist.find((entry) => entry.key === key)
    if (!application || !item?.fileName) return refuse(404, 'No Record Found.')
    if (item.restricted) {
      if (!currentStaff()?.confidential) {
        writeAudit('Refused Request', `Application ${application.code}`, `Refused: ${item.label} needs the Confidential Documents right.`)
        return refuse(403, 'This Document Requires The Confidential Documents Right.')
      }
      writeAudit('Sensitive View', `Application ${application.code}`, `Confidential document viewed: ${item.label}.`, 'Formation Decisions')
      return ok(item.fileName, 'Document Opened. The View Was Written To The Audit Log.')
    }
    return ok(item.fileName, 'Document Opened.')
  },

  accept: (id: number, input: AcceptInput) => {
    const application = find(id)
    if (!application) return refuse(404, 'No Record Found.')
    if (!hasGroup(currentStaff(), 'Formation Decisions')) return refuse(403, 'You Need The Formation Decisions Group To Accept An Application.')
    if (application.status !== 'Ready') return refuse(400, 'Only A Ready Application Can Be Accepted.')
    const seminarianId = nextId(db.seminarians)
    const person: Seminarian = {
      id: seminarianId, seminaryId: application.seminaryId, title: '', firstName: application.firstName, lastName: application.lastName, email: application.email, dateOfBirth: application.dateOfBirth,
      sponsorId: application.sponsorId, path: application.path, stage: input.stage, yearLevel: input.yearLevel, formatorId: input.formatorId, spiritualDirector: null, spiritualDirectorStaffId: null,
      status: 'Active', religiousStage: null, hasAccount: false,
    }
    db.seminarians.push(person)
    // His record starts from the application: contact, parish, guardian, the admission papers (the Documents tab) and the consent form.
    const consent = application.checklist.find((item) => item.key === 'consent')?.status === 'Received'
    db.records[seminarianId] = recordFor(person, input.startDate, {
      phone: application.phone, address: application.address, city: application.city, state: application.state, parish: application.parish, guardian: application.guardian,
      documents: structuredClone(application.checklist), consent: consent ? 'Signed' : 'Not Signed', consentDate: consent ? TODAY : null,
      history: [{ at: nowStamp(), by: currentUserName(), text: `Admitted from ${application.code}; starts in ${input.stage} (${input.yearLevel}) on ${input.startDate}.` }],
    })
    application.status = 'Accepted'
    application.seminarianId = seminarianId
    log(application, `Accepted; starts in ${input.stage} (${input.yearLevel}) on ${input.startDate}. Sponsor notified.`)
    pushNotification(application.seminaryId, 'Application', `${nameOf(application)} was admitted (${input.stage}).`, '/seminarians')
    writeAudit('Create', `Seminarian · ${nameOf(application)}`, `Admitted from ${application.code}; sponsor notified.`, 'Formation Decisions')
    return ok(seminarianId, `${nameOf(application)} Admitted. Sponsor Notified.`)
  },

  returnToSponsor: (id: number, reason: string) => {
    const application = find(id)
    if (!application) return refuse(404, 'No Record Found.')
    if (!hasGroup(currentStaff(), 'Formation Decisions')) return refuse(403, 'You Need The Formation Decisions Group To Return An Application.')
    if (application.status === 'Accepted' || application.status === 'Returned') return refuse(400, 'This Application Is Closed.')
    application.status = 'Returned'
    application.returnReason = reason
    log(application, `Returned to the sponsor: ${reason}`)
    writeAudit('Edit', `Application ${application.code}`, 'Returned to the sponsor with a reason.', 'Formation Decisions')
    return ok(null, 'Returned To Sponsor.')
  },
}
