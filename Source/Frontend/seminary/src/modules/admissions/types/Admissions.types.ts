import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The list query of `GetApplications`: the page, the sort (ReceivedOn, Applicant, Status), the search and the status filter. */
export interface ApplicationQuery extends PageQuery {
  status?: number
}

/** The columns shared by a list row and the application (`ApplicationBaseResult`). Source: 1 Sent From Sponsor, 2 Paper; Status: 1 New ... 5 Returned. */
interface ApplicationBase {
  id: number
  applicationNumber: string
  source: number
  sponsorType: number
  sponsorName: string | null
  path: number
  startYear: string
  status: number
}

/** The number of applications of the seminary, in all and by status (`ApplicationCountsResult`): the counts beside the tabs. */
export interface ApplicationCounts {
  allCount: number
  newCount: number
  missingItemsCount: number
  readyCount: number
  acceptedCount: number
  returnedCount: number
}

/** One row of the list (`ApplicationListResult`). */
export interface ApplicationRow extends ApplicationBase {
  applicant: string
  receivedOn: string
  missingCount: number
}

/** One school of the education history. */
export interface EducationRow {
  school: string
  program: string | null
  years: string | null
}

/** One application (`ApplicationResult`). */
export interface Application extends ApplicationBase {
  sentByName: string | null
  sentOn: string | null
  firstName: string
  middleName: string | null
  lastName: string
  dateOfBirth: string
  email: string | null
  mobile: string | null
  addressLine: string | null
  city: string | null
  stateName: string | null
  stateId: number | null
  countryId: number | null
  countryName: string | null
  zipCode: string | null
  homeParish: string | null
  sponsorId: number
  sponsorContact: string | null
  intendedStageId: number | null
  startStageReason: string | null
  priorFormation: string | null
  education: EducationRow[]
  guardianName: string | null
  guardianEmail: string | null
  guardianPhone: string | null
  applicationDate: string
  returnReason: string | null
  seminarianId: number | null
  parishCity: string | null
  parishPastor: string | null
  parishPhone: string | null
  fatherName: string | null
  fatherOccupation: string | null
  fatherPhone: string | null
  fatherEmail: string | null
  motherName: string | null
  motherOccupation: string | null
  motherPhone: string | null
  motherEmail: string | null
  isUsCitizen: boolean | null
  originCountryId: number | null
  originCountryName: string | null
  ethnicity: string | null
  age: number
  canDecide: boolean
  canSeeRestricted: boolean
}

/** One checklist row (`ApplicationItemResult`). Status: 1 Missing, 2 Received, 3 Waived. */
export interface ChecklistItem {
  id: number
  checklistItemId: number
  label: string
  code: string | null
  isRequired: boolean
  isConfidential: boolean
  hasExpiry: boolean
  status: number
  receivedOn: string | null
  expiresOn: string | null
  documentId: number | null
  fileName: string | null
  note: string | null
}

/** A signed link to one paper (`DocumentLinkResult`): the browser opens `VITE_DOC_BASE_URL/seminary/files/{relativePath}?token={token}` until `expiresAt`. */
export interface DocumentLink {
  relativePath: string
  token: string
  expiresAt: string
  fileName: string
  contentType: string
}

/** One activity row (an audit row of the application). */
export interface ActivityEntry {
  at: string
  by: string | null
  text: string | null
}

/** The answer of `GetApplication`. */
export interface ApplicationDetail {
  application: Application
  items: ChecklistItem[]
  activity: ActivityEntry[]
}

/** One option of a lookup. */
export interface LookupOption {
  id: number
  name: string
}

/** The answer of `GetApplicationLookups`. */
export interface AdmissionLookups {
  /** `isOwner`: the diocese or congregation that owns this seminary (Add Application chooses it); `contact`: its default Sponsor Contact (script 646). */
  sponsors: (LookupOption & { sponsorType: number; isOwner: boolean; contact: string | null })[]
  formators: LookupOption[]
  yearLevels: (LookupOption & { stageId: number })[]
  currentAcademicYear: string | null
  countries: LookupOption[]
  states: (LookupOption & { countryId: number })[]
  /** The active ethnicities of the master list (script 943). */
  ethnicities: LookupOption[]
}

/** A possible existing record (`DuplicateResult`). Kind: 1 Seminarian, 2 Application. */
export interface DuplicateMatch extends LookupOption {
  kind: number
  dateOfBirth: string
  email: string | null
  detail: string | null
}

/** The identity sent to `GetApplicationDuplicates`. */
export interface DuplicateQuery {
  firstName: string
  lastName: string
  dateOfBirth: string
  email?: string
}

/** The body of `SaveApplication` (`ApplicationDTO`). */
export interface ApplicationInput extends DuplicateQuery {
  mobile?: string
  addressLine?: string
  city?: string
  countryId: number
  stateId: number
  zipCode: string
  homeParish?: string
  sponsorType: number
  sponsorId: number
  sponsorContact?: string
  path: number
  startYear: string
  stageId?: number
  startStageReason?: string
  priorFormation?: string
  education: EducationRow[]
  guardianName?: string
  guardianEmail?: string
  guardianPhone?: string
  parishCity?: string
  parishPastor?: string
  parishPhone?: string
  fatherName?: string
  fatherOccupation?: string
  fatherPhone?: string
  fatherEmail?: string
  motherName?: string
  motherOccupation?: string
  motherPhone?: string
  motherEmail?: string
  isUsCitizen?: boolean
  originCountryId?: number
  ethnicity?: string
}

/** The body of `UpdateApplication` (`ApplicationUpdateDTO`): Edit Application. */
export interface ApplicationUpdateInput extends ApplicationInput {
  id: number
}

/** The body of `UpdateChecklistItem`. */
export interface ChecklistItemInput {
  itemId: number
  status: number
  note?: string
}

/** The body of `AcceptApplication`. */
export interface AcceptInput {
  id: number
  startDate: string
  stageId: number
  yearLevelId?: number
  formatorStaffId?: number
}

/** The body of `ReturnApplication`. */
export interface ReturnInput {
  id: number
  reason: string
}

/** The tab of the Admissions list: every application, or one status. */
export type AdmissionsTab = 'all' | '1' | '2' | '3' | '4' | '5'

export interface EducationValues {
  school: string
  program: string
  years: string
}

/** Add Application (a paper application). */
export interface ApplicationFormValues {
  firstName: string
  lastName: string
  dateOfBirth: string
  email: string
  phone: string
  address: string
  city: string
  /** The country id as text (`dbo.Country`). */
  countryId: string
  /** The state id as text (`dbo.State`), a state of the country. */
  stateId: string
  zipCode: string
  parish: string
  parishCity: string
  parishPastor: string
  parishPhone: string
  fatherName: string
  fatherOccupation: string
  fatherPhone: string
  fatherEmail: string
  motherName: string
  motherOccupation: string
  motherPhone: string
  motherEmail: string
  /** 'yes', 'no' or '' (not answered). */
  usCitizen: string
  /** The country of origin id as text, asked when not a United States citizen. */
  originCountryId: string
  ethnicity: string
  guardianName: string
  guardianEmail: string
  guardianPhone: string
  sponsorId: string
  sponsorContact: string
  path: string
  startYear: string
  education: EducationValues[]
  priorFormation: string
  startingStageOther: boolean
  startingStage: string
  startingStageReason: string
}

export interface AcceptValues {
  startDate: string
  stage: string
  yearLevel: string
  formatorId: string
}

export interface ReasonValues {
  reason: string
}

export interface FileValues {
  files: File[]
}
