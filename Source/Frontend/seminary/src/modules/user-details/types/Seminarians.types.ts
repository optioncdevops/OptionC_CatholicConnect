import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The list query of `GetSeminarians`: the page, the sort (Name, Stage, Status, EntryDate), the search and the status and stage filters. */
export interface SeminarianQuery extends PageQuery {
  status?: number
  stageId?: number
}

/** The columns shared by a list row and the profile (`SeminarianBaseResult`). Status: 1 Active ... 7 Closed; Access: 1 Full, 2 Summary. */
interface SeminarianBase {
  id: number
  seminarianNumber: string
  sponsorName: string | null
  sponsorType: number
  path: number
  stageId: number | null
  stageName: string | null
  yearLevel: string | null
  formatorName: string | null
  status: number
  entryDate: string
  access: number
}

/** One row of the list (`SeminarianListResult`). */
export interface SeminarianRow extends SeminarianBase {
  name: string
  leaveAwaitingSponsor: boolean
}

/** The profile of one seminarian (`SeminarianProfileResult`); the full-only columns are null for a Faculty summary. */
export interface SeminarianProfile extends SeminarianBase {
  firstName: string
  middleName: string | null
  lastName: string
  religiousName: string | null
  dateOfBirth: string
  age: number
  email: string | null
  mobile: string | null
  yearLevelId: number | null
  isProfessedReligious: boolean
  sponsorContact: string | null
  spiritualDirector: string | null
  spiritualDirectorFrom: string | null
  addressLine: string | null
  city: string | null
  stateName: string | null
  homeParish: string | null
  guardianName: string | null
  guardianEmail: string | null
  guardianPhone: string | null
  consentStatus: number
  consentSignedOn: string | null
  consentRevokedOn: string | null
  leaveStart: string | null
  leaveExpectedReturn: string | null
  leaveSponsorApproval: number | null
  daysInStage: number | null
  canChangeStatus: boolean
  canSeeRestricted: boolean
}

/** One stage of the stage history. */
export interface StageHistoryRow {
  id: number
  stageId: number
  stageName: string
  yearLevel: string | null
  startDate: string | null
  endDate: string | null
  status: number
  pausedDays: number
  isSkip: boolean
  reason: string | null
  days: number
}

/** One paper of the seminarian (latest version). VerificationStatus: 1 Pending, 2 Verified, 3 Rejected. */
export interface SeminarianDocument {
  id: number
  documentName: string
  fileName: string | null
  versionNumber: number
  isConfidential: boolean
  verificationStatus: number
  uploadedAt: string
}

/** One change of the seminarian (an audit row). */
export interface HistoryEntry {
  at: string
  by: string | null
  text: string | null
}

/** The Minor Seminary transition. Outcome: 1 Continuing, 2 Not Continuing. */
export interface MinorTransition {
  transitionDate: string
  fromSeminary: string | null
  toSeminary: string | null
  isCompleted: boolean
  completionDate: string | null
  recommendation: string | null
  newPath: number | null
  outcome: number
  notContinuedReason: string | null
}

/** The answer of `GetSeminarian`. */
export interface SeminarianDetail {
  profile: SeminarianProfile
  stageHistory: StageHistoryRow[]
  documents: SeminarianDocument[]
  history: HistoryEntry[]
  transition: MinorTransition | null
}

/** One option of a lookup. */
export interface LookupOption {
  id: number
  name: string
}

/** A status change reason; `appliesTo` lists the change types it is offered for ("1,3,4"), null for every type. */
export interface ReasonOption extends LookupOption {
  appliesTo: string | null
}

/** The answer of `GetSeminarianLookups`. */
export interface SeminarianLookups {
  stages: LookupOption[]
  yearLevels: (LookupOption & { stageId: number })[]
  formators: LookupOption[]
  reasons: ReasonOption[]
  seminaries: LookupOption[]
}

/** The body of `ChangeSeminarianStatus`. ChangeType: 1 Leave, 2 Return, 3 Withdrawal, 4 Dismissal, 5 Readmission, 6 Minor Seminary Transition. */
export interface ChangeStatusInput {
  id: number
  changeType: number
  effectiveDate: string
  expectedReturnDate?: string
  reasonId?: number
  summary: string
  toSeminaryId?: number
  isCompleted: boolean
  recommendation?: string
  newPath?: number
  notContinuing: boolean
  notContinuedReason?: string
}

/** The tabs of the profile. */
export type ProfileTab = 'personal' | 'sponsor' | 'formation' | 'documents' | 'history'

/** The filters of the list (sent to the API). */
export interface SeminarianFilters {
  stage: string | null
  status: string | null
}

/** The Change Status dialog. */
export interface ChangeStatusValues {
  changeType: string
  effectiveDate: string
  reasonId: string
  summary: string
  expectedReturn: string
  toSeminaryId: string
  completed: boolean
  recommendation: string
  newPath: string
  notContinuing: boolean
  notContinuingReason: string
}
