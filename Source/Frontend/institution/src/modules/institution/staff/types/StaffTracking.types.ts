import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The status of a person's safe-environment record (`dbo.fn_InstitutionSafeEnvironmentStatus`): 1 Compliant, 2 Due Soon, 3 Expired, 4 Not Cleared. */
export type SafeEnvironmentStatus = 1 | 2 | 3 | 4

/** The kind of a credential: 1 Licence, 2 Certification, 3 Catechist / Religion Teacher Certification. */
export type CredentialKind = 1 | 2 | 3

/** The expiry of a credential: 1 Valid, 2 Due Soon (within 90 days), 3 Expired. */
export type CredentialExpiryStatus = 1 | 2 | 3

/** The Safe Environment tab (`SafeEnvironment/GetSafeEnvironment`): `id` is null while the person has no record; the copy is described, never its stored name. */
export interface SafeEnvironmentRecord {
  id: number | null
  backgroundCheckOn: string | null
  backgroundCheckResult: number | null
  trainingProgram: string | null
  trainingCompletedOn: string | null
  renewalDueOn: string | null
  notes: string | null
  originalFileName: string | null
  contentType: string | null
  sizeBytes: number | null
  updatedAt: string | null
  status: SafeEnvironmentStatus
  isCurrent: boolean
}

/** The values of the safe-environment form (dates as `yyyy-MM-dd`). */
export interface SafeEnvironmentFormValues {
  backgroundCheckOn: string
  backgroundCheckResult: string
  trainingProgram: string
  trainingCompletedOn: string
  renewalDueOn: string
  notes: string
}

/** The described fields of a safe-environment save. */
export interface SafeEnvironmentFieldsInput {
  backgroundCheckOn?: string
  backgroundCheckResult?: number
  trainingProgram?: string
  trainingCompletedOn?: string
  renewalDueOn?: string
  notes?: string
}

/** The multipart body of `SafeEnvironment/SaveSafeEnvironment`. */
export interface SafeEnvironmentInput extends SafeEnvironmentFieldsInput {
  staffId: number
  file?: File
}

/** The multipart body of `SafeEnvironment/UpdateSafeEnvironment`: a new file replaces the copy, `removeFile` clears it. */
export interface SafeEnvironmentUpdateInput extends SafeEnvironmentFieldsInput {
  id: number
  file?: File
  removeFile: boolean
}

/** One credential of a person (`StaffCredential/GetStaffCredentials`). */
export interface StaffCredentialRow {
  id: number
  credentialKind: CredentialKind
  credentialTypeId: number
  credentialTypeName: string
  number: string | null
  issuedBy: string | null
  level: string | null
  hours: number | null
  issuedOn: string | null
  expiresOn: string | null
  expiryStatus: CredentialExpiryStatus
  originalFileName: string | null
  contentType: string | null
  sizeBytes: number | null
}

/** One credential with its notes (`StaffCredential/GetStaffCredentialById`). */
export interface StaffCredentialDetail extends StaffCredentialRow {
  notes: string | null
}

/** A credential type (`StaffCredential/GetCredentialTypes`): `credentialKind` null = Other, offered for every kind. */
export interface CredentialTypeOption {
  id: number
  name: string
  credentialKind: CredentialKind | null
}

/** The query of a credential list: the person, the kind and the paging. */
export interface StaffCredentialQuery extends PageQuery {
  staffId: number
  credentialKind: CredentialKind
}

/** The values of the credential form (dates as `yyyy-MM-dd`, hours as text). */
export interface StaffCredentialFormValues {
  credentialTypeId: string
  number: string
  issuedBy: string
  level: string
  hours: string
  issuedOn: string
  expiresOn: string
  notes: string
}

/** The described fields of a credential save. */
export interface StaffCredentialFieldsInput {
  credentialTypeId: number
  number?: string
  issuedBy?: string
  level?: string
  hours?: number
  issuedOn?: string
  expiresOn?: string
  notes?: string
}

/** The multipart body of `StaffCredential/SaveStaffCredential`. */
export interface StaffCredentialInput extends StaffCredentialFieldsInput {
  staffId: number
  credentialKind: CredentialKind
  file?: File
}

/** The multipart body of `StaffCredential/UpdateStaffCredential` (the kind is kept). */
export interface StaffCredentialUpdateInput extends StaffCredentialFieldsInput {
  id: number
  file?: File
  removeFile: boolean
}

/** One row of the person's role history (`StaffRecognition/GetServiceRecord`). */
export interface StaffRoleHistoryRow {
  id: number
  jobRoleName: string
  categoryName: string
  dateFrom: string
  dateTo: string | null
  isCongregationAssigned: boolean
}

/** A milestone the person has reached and has no award for. */
export interface StaffMilestone {
  milestoneYears: number
  title: string
}

/** The service record of a person: years of service (gaps excluded), the role history and the milestone suggestions. */
export interface StaffServiceRecord {
  serviceDays: number
  yearsOfService: number
  firstDateFrom: string | null
  isCurrent: boolean
  roleHistory: StaffRoleHistoryRow[]
  milestones: StaffMilestone[]
}

/** One award of a person (`StaffRecognition/GetStaffRecognitions`). */
export interface StaffRecognitionRow {
  id: number
  title: string
  awardedBy: string | null
  awardedOn: string
  milestoneYears: number | null
}

/** One award with its note (`StaffRecognition/GetStaffRecognitionById`). */
export interface StaffRecognitionDetail extends StaffRecognitionRow {
  note: string | null
}

/** The query of the awards of a person. */
export interface StaffRecognitionQuery extends PageQuery {
  staffId: number
}

/** The values of the recognition form. */
export interface StaffRecognitionFormValues {
  title: string
  awardedBy: string
  awardedOn: string
  milestoneYears: string
  note: string
}

/** The fields of a recognition save. */
export interface StaffRecognitionFieldsInput {
  title: string
  awardedBy?: string
  awardedOn: string
  milestoneYears?: number
  note?: string
}

/** The body of `StaffRecognition/SaveStaffRecognition`. */
export interface StaffRecognitionInput extends StaffRecognitionFieldsInput {
  staffId: number
}

/** The body of `StaffRecognition/UpdateStaffRecognition`. */
export interface StaffRecognitionUpdateInput extends StaffRecognitionFieldsInput {
  id: number
}

/** What the recognition dialog edits: a new award (optionally a confirmed milestone) or a stored one. */
export interface StaffRecognitionTarget {
  id?: number
  milestone?: StaffMilestone
}

/** The Exit tab (`StaffExit/GetStaffExit`): `id` is null while no exit is recorded; the flags tell what the caller may do. */
export interface StaffExitRecord {
  id: number | null
  staffId: number | null
  exitOn: string | null
  exitReasonId: number | null
  exitReasonName: string | null
  eligibleToRehire: boolean | null
  note: string | null
  isCurrent: boolean
  isCongregationAssigned: boolean
  adminOnly: boolean
}

/** An exit reason (`StaffExit/GetExitReasons`). */
export interface ExitReasonOption {
  id: number
  name: string
}

/** The values of the exit form. */
export interface StaffExitFormValues {
  exitOn: string
  exitReasonId: string
  eligibleToRehire: boolean
  note: string
}

/** The fields of an exit save. */
export interface StaffExitFieldsInput {
  exitReasonId: number
  eligibleToRehire: boolean
  note?: string
}

/** The body of `StaffExit/SaveStaffExit`. */
export interface StaffExitInput extends StaffExitFieldsInput {
  staffId: number
  exitOn: string
}

/** The body of `StaffExit/UpdateStaffExit` (the date is kept). */
export interface StaffExitUpdateInput extends StaffExitFieldsInput {
  id: number
}
