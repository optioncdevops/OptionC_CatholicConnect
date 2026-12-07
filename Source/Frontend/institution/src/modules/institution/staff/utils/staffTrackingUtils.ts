import type { TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, intToText, toNumberOrUndefined, toPositiveInt, valueToText } from '@app/utilities/valueConvert'
import type {
  CredentialExpiryStatus,
  CredentialKind,
  CredentialTypeOption,
  ExitReasonOption,
  SafeEnvironmentFieldsInput,
  SafeEnvironmentFormValues,
  SafeEnvironmentRecord,
  SafeEnvironmentStatus,
  StaffCredentialDetail,
  StaffCredentialFieldsInput,
  StaffCredentialFormValues,
  StaffCredentialQuery,
  StaffExitFieldsInput,
  StaffExitFormValues,
  StaffExitRecord,
  StaffMilestone,
  StaffRecognitionDetail,
  StaffRecognitionFieldsInput,
  StaffRecognitionFormValues,
  StaffRecognitionQuery,
} from '../types/StaffTracking.types'

/** The grantable features of the staff tracking without a menu link (script 685): Safe Environment and Licences And Certifications. */
export const TRACKING_FEATURE = Object.freeze({ safeEnvironment: 11, credentials: 12 } as const)

/** The credential kinds and their names. */
export const CREDENTIAL_KIND = Object.freeze({ licence: 1, certification: 2, catechist: 3 } as const)

/** The names of the credential kinds (the titles of the tables and dialogs). */
export const CREDENTIAL_KIND_NAMES: Readonly<Record<CredentialKind, string>> = Object.freeze({ 1: 'Licence', 2: 'Certification', 3: 'Catechist Certification' })

/** The background check results (1 Cleared, 2 Pending, 3 Not Cleared). */
export const BACKGROUND_CHECK_OPTIONS = [
  { value: '1', label: 'Cleared' },
  { value: '2', label: 'Pending' },
  { value: '3', label: 'Not Cleared' },
] as const

/** The milestone options of an award (none, 5, 10, 25 years). */
export const MILESTONE_OPTIONS = [
  { value: '5', label: '5 Years' },
  { value: '10', label: '10 Years' },
  { value: '25', label: '25 Years' },
] as const

const SAFE_STATUS: Readonly<Record<SafeEnvironmentStatus, { label: string; tone: BadgeTone }>> = Object.freeze({
  1: { label: 'Compliant', tone: 'success' },
  2: { label: 'Due Soon', tone: 'warning' },
  3: { label: 'Expired', tone: 'danger' },
  4: { label: 'Not Cleared', tone: 'danger' },
})

const EXPIRY_STATUS: Readonly<Record<CredentialExpiryStatus, { label: string; tone: BadgeTone }>> = Object.freeze({
  1: { label: 'Valid', tone: 'success' },
  2: { label: 'Due Soon', tone: 'warning' },
  3: { label: 'Expired', tone: 'danger' },
})

/** The label and tone of a safe-environment status. */
export const safeStatusOf = (status: SafeEnvironmentStatus) => SAFE_STATUS[status]

/** The label and tone of a credential expiry status. */
export const expiryStatusOf = (status: CredentialExpiryStatus) => EXPIRY_STATUS[status]

/** The name of a background check result, `-` when none. */
export const backgroundCheckName = (result: number | null): string => BACKGROUND_CHECK_OPTIONS.find((option) => option.value === intToText(result))?.label ?? '-'

/** The safe-environment form of a stored record (an empty form when there is none). */
export const toSafeEnvironmentFormValues = (row: SafeEnvironmentRecord | undefined): SafeEnvironmentFormValues => ({
  backgroundCheckOn: isoDatePart(row?.backgroundCheckOn),
  backgroundCheckResult: intToText(row?.backgroundCheckResult),
  trainingProgram: row?.trainingProgram ?? '',
  trainingCompletedOn: isoDatePart(row?.trainingCompletedOn),
  renewalDueOn: isoDatePart(row?.renewalDueOn),
  notes: row?.notes ?? '',
})

/** The fields of a safe-environment save (an empty value is not sent). */
export const toSafeEnvironmentFieldsInput = (v: SafeEnvironmentFormValues): SafeEnvironmentFieldsInput => ({
  backgroundCheckOn: emptyToUndefined(v.backgroundCheckOn),
  backgroundCheckResult: toPositiveInt(v.backgroundCheckResult),
  trainingProgram: emptyToUndefined(v.trainingProgram),
  trainingCompletedOn: emptyToUndefined(v.trainingCompletedOn),
  renewalDueOn: emptyToUndefined(v.renewalDueOn),
  notes: emptyToUndefined(v.notes),
})

/** The query of a credential list from the table state. */
export const toCredentialQuery = (state: TableState, staffId: number, credentialKind: CredentialKind): StaffCredentialQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  staffId,
  credentialKind,
})

/** The options of a credential type select. */
export const toCredentialTypeOptions = (types: readonly CredentialTypeOption[]) => types.map((item) => ({ value: idToText(item.id), label: item.name }))

/** The credential form of a stored credential (an empty form for a new one). */
export const toCredentialFormValues = (row: StaffCredentialDetail | undefined): StaffCredentialFormValues => ({
  credentialTypeId: idToText(row?.credentialTypeId),
  number: row?.number ?? '',
  issuedBy: row?.issuedBy ?? '',
  level: row?.level ?? '',
  hours: valueToText(row?.hours),
  issuedOn: isoDatePart(row?.issuedOn),
  expiresOn: isoDatePart(row?.expiresOn),
  notes: row?.notes ?? '',
})

/** The fields of a credential save (an empty value is not sent). */
export const toCredentialFieldsInput = (v: StaffCredentialFormValues): StaffCredentialFieldsInput => ({
  credentialTypeId: toPositiveInt(v.credentialTypeId) ?? 0,
  number: emptyToUndefined(v.number),
  issuedBy: emptyToUndefined(v.issuedBy),
  level: emptyToUndefined(v.level),
  hours: toNumberOrUndefined(v.hours),
  issuedOn: emptyToUndefined(v.issuedOn),
  expiresOn: emptyToUndefined(v.expiresOn),
  notes: emptyToUndefined(v.notes),
})

/** The query of the awards from the table state. */
export const toRecognitionQuery = (state: TableState, staffId: number): StaffRecognitionQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  staffId,
})

/** The recognition form of a stored award, of a confirmed milestone, or empty. */
export const toRecognitionFormValues = (row: StaffRecognitionDetail | undefined, milestone: StaffMilestone | undefined, today: string): StaffRecognitionFormValues => ({
  title: row?.title ?? milestone?.title ?? '',
  awardedBy: row?.awardedBy ?? '',
  awardedOn: row ? isoDatePart(row.awardedOn) : today,
  milestoneYears: intToText(row?.milestoneYears ?? milestone?.milestoneYears),
  note: row?.note ?? '',
})

/** The fields of a recognition save. */
export const toRecognitionFieldsInput = (v: StaffRecognitionFormValues): StaffRecognitionFieldsInput => ({
  title: v.title.trim(),
  awardedBy: emptyToUndefined(v.awardedBy),
  awardedOn: v.awardedOn,
  milestoneYears: toPositiveInt(v.milestoneYears),
  note: emptyToUndefined(v.note),
})

/** The options of the exit reason select. */
export const toExitReasonOptions = (reasons: readonly ExitReasonOption[]) => reasons.map((item) => ({ value: idToText(item.id), label: item.name }))

/** The exit form of a stored exit, or a new one on today. */
export const toExitFormValues = (row: StaffExitRecord | undefined, today: string): StaffExitFormValues => ({
  exitOn: row?.exitOn ? isoDatePart(row.exitOn) : today,
  exitReasonId: idToText(row?.exitReasonId),
  eligibleToRehire: row?.eligibleToRehire ?? false,
  note: row?.note ?? '',
})

/** The fields of an exit save. */
export const toExitFieldsInput = (v: StaffExitFormValues): StaffExitFieldsInput => ({
  exitReasonId: toPositiveInt(v.exitReasonId) ?? 0,
  eligibleToRehire: v.eligibleToRehire,
  note: emptyToUndefined(v.note),
})
