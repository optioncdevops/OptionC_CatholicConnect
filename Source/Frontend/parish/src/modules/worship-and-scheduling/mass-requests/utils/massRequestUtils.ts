import type { TableState } from '@app/components/dataTable'
import type { DateRange } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { formatDate, toInputDate } from '@app/utilities/dateFormat'
import { formatAmount } from '@app/utilities/format'
import { formatUsPhone } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, intToText, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  MassRequest,
  MassRequestApproveFormValues,
  MassRequestChurch,
  MassRequestApproveInput,
  MassRequestFormValues,
  MassRequestInput,
  MassRequestKind,
  MassRequestMember,
  MassRequestOptions,
  MassRequestQuery,
  MassRequestRow,
  MassRequestRejectFormValues,
  MassRequestRejectInput,
  MassRequestStatus,
  MassRequestUpdateInput,
} from '../types/MassRequest.types'
import { MASS_REQUEST_KINDS } from '../validators/MassRequest.validator'

/** The routes of the module (the `RoutePath` of feature 62, script 148, and its form pages). */
export const MASS_REQUEST_PATHS = Object.freeze({ list: '/mass-requests', add: '/add-mass-request', edit: '/edit-mass-request' } as const)

/** The status values of the API as text (`MassRequestStatus`). */
export const MASS_REQUEST_STATUSES = Object.freeze({ requested: '1', approved: '2', rejected: '3' } as const)

/** The statuses of the status filter. */
export const MASS_REQUEST_STATUS_OPTIONS: readonly { value: string; label: string }[] = [
  { value: MASS_REQUEST_STATUSES.requested, label: 'Requested' },
  { value: MASS_REQUEST_STATUSES.approved, label: 'Approved' },
  { value: MASS_REQUEST_STATUSES.rejected, label: 'Rejected' },
]

/** The requester kinds (the legacy RequestBy). */
const KIND_OPTIONS: readonly { value: string; label: string }[] = [
  { value: MASS_REQUEST_KINDS.family, label: 'Family' },
  { value: MASS_REQUEST_KINDS.visitor, label: 'Visitor' },
  { value: MASS_REQUEST_KINDS.member, label: 'Member' },
]

/** The Request By choices of the staff form: Family and Visitor, and Member only for a request a member made (the legacy form). */
export const requesterKindOptions = (includeMember: boolean): { value: string; label: string }[] =>
  KIND_OPTIONS.filter((option) => includeMember || option.value !== MASS_REQUEST_KINDS.member)

/** "Family", "Visitor", "Member" or `''`. */
export const requesterKindText = (kind: number | null | undefined): string => KIND_OPTIONS.find((option) => option.value === intToText(kind))?.label ?? ''

/** "Requested", "Approved", "Rejected" or `''`. */
export const massRequestStatusText = (status: number | null | undefined): string => MASS_REQUEST_STATUS_OPTIONS.find((option) => option.value === intToText(status))?.label ?? ''

/** The badge tone of a status. */
export const massRequestStatusTone = (status: MassRequestStatus): BadgeTone => (status === 2 ? 'success' : status === 3 ? 'danger' : 'warning')

/** True while a request may still be changed, deleted or decided (status 1 Requested; the API checks it again). */
export const isRequested = (row: { status: MassRequestStatus }): boolean => row.status === 1

/** The id the edit form received in `location.state` (`{ id }`), or `undefined`. */
export const massRequestIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The status filter text as the API value, or `undefined` for all. */
const toStatus = (text: string): MassRequestStatus | undefined => {
  const value = toNumberOrUndefined(text)
  return value === 1 || value === 2 || value === 3 ? value : undefined
}

/** The requester kind text as the API value (Family when the text is not a kind). */
const toKind = (text: string): MassRequestKind => {
  const value = toNumberOrUndefined(text)
  return value === 2 || value === 3 ? value : 1
}

/** The query of the list from the table state and the filters: the page, the sort, the search, the status and the request dates that are set. */
export const toMassRequestQuery = (state: TableState, status: string, range: DateRange): MassRequestQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  status: toStatus(status),
  fromDate: emptyToUndefined(range.from),
  toDate: emptyToUndefined(range.to),
})

/** The values of a new request: a family request at the parish, preselected (the API answers the parish first; staff), or a request of the caller's own member (role 10). */
export const emptyMassRequest = (options?: MassRequestOptions): MassRequestFormValues => ({
  requesterKind: options?.isMemberView ? MASS_REQUEST_KINDS.member : MASS_REQUEST_KINDS.family,
  memberId: options?.isMemberView ? idToText(options.ownMember?.memberId) : '',
  churchId: idToText(options?.churches[0]?.id),
  firstName: '',
  lastName: '',
  email: '',
  mobile: '',
  dedicatedTo: '',
  intention: '',
  firstChoiceDate: '',
  secondChoiceDate: '',
  additionalInformation: '',
})

/**
 * The Parish choices of the form: the parish only, the first church the API answers (the mission parishes after it are not offered in the Parish app, owner decision).
 * The edit of an older request made for a mission parish keeps that church as a choice, so the stored value still shows and saves unchanged.
 */
export const parishChurchOptions = (churches: readonly MassRequestChurch[], stored?: Pick<MassRequest, 'churchId' | 'churchName'>): { value: string; label: string }[] => {
  const parish = churches.slice(0, 1).map((church) => ({ value: idToText(church.id), label: church.name }))
  return stored && !parish.some((option) => option.value === idToText(stored.churchId)) ? [...parish, { value: idToText(stored.churchId), label: stored.churchName }] : parish
}

/** The form values of a stored request. */
export const toMassRequestFormValues = (request: MassRequest): MassRequestFormValues => ({
  requesterKind: intToText(request.requesterKind),
  memberId: idToText(request.memberId),
  churchId: idToText(request.churchId),
  firstName: request.requesterKind === 2 ? request.firstName : '',
  lastName: request.requesterKind === 2 ? request.lastName : '',
  email: request.email,
  mobile: formatUsPhone(request.mobile),
  dedicatedTo: request.dedicatedTo ?? '',
  intention: request.intention,
  firstChoiceDate: toInputDate(request.firstChoiceDate),
  secondChoiceDate: toInputDate(request.secondChoiceDate),
  additionalInformation: request.additionalInformation ?? '',
})

/** The body of an add from the form values; a visitor sends the names, a family or member request the member (the API keeps the member's family). */
export const toMassRequestInput = (values: MassRequestFormValues): MassRequestInput => {
  const kind = toKind(values.requesterKind)
  const isVisitor = kind === 2
  return {
    churchId: toPositiveInt(values.churchId),
    requesterKind: kind,
    memberId: isVisitor ? undefined : toPositiveInt(values.memberId),
    firstName: isVisitor ? emptyToUndefined(values.firstName.trim()) : undefined,
    lastName: isVisitor ? emptyToUndefined(values.lastName.trim()) : undefined,
    email: emptyToUndefined(values.email.trim()),
    mobile: emptyToUndefined(values.mobile.trim()),
    dedicatedTo: emptyToUndefined(values.dedicatedTo.trim()),
    intention: values.intention.trim(),
    firstChoiceDate: values.firstChoiceDate,
    secondChoiceDate: emptyToUndefined(values.secondChoiceDate),
    additionalInformation: emptyToUndefined(values.additionalInformation.trim()),
  }
}

/** The body of an update. */
export const toMassRequestUpdateInput = (id: number, values: MassRequestFormValues): MassRequestUpdateInput => ({ id, ...toMassRequestInput(values) })

/** The body of an approval. */
export const toMassRequestApproveInput = (id: number, values: MassRequestApproveFormValues): MassRequestApproveInput => ({ id, paymentAmount: toNumberOrUndefined(values.paymentAmount) ?? 0 })

/** The body of a rejection. */
export const toMassRequestRejectInput = (id: number, values: MassRequestRejectFormValues): MassRequestRejectInput => ({ id, reason: values.reason.trim() })

/** The label of a member in the picker: "Last, First (Family, Code)". */
export const memberOptionLabel = (member: Pick<MassRequestMember, 'firstName' | 'lastName' | 'familyName' | 'code'>): string =>
  `${member.lastName}, ${member.firstName} (${member.familyName}${member.code ? `, ${member.code}` : ''})`

/** A CSV of the requests on the page for the Export button (the member view leaves out the requester and the contact); a cell that starts with = + - or @ is kept as text so a spreadsheet does not run it. */
export const massRequestsCsv = (rows: readonly MassRequestRow[], memberView: boolean): string => {
  const cell = (value: string): string => {
    const safe = /^[=+\-@]/.test(value) ? `'${value}` : value
    return /[",\n\r]/.test(safe) ? `"${safe.replace(/"/g, '""')}"` : safe
  }
  const head = memberView
    ? ['Dedicated To', 'Intention', 'First Choice Date', 'Second Choice Date', 'Approval Status', 'Date Of Response', 'Reason']
    : ['Request By', 'Family Name', 'Requester Name', 'Dedicated To', 'Intention', 'Email', 'Mobile Number', 'Parish', 'First Choice Date', 'Second Choice Date', 'Approval Status', 'Amount', 'Date Of Response', 'Request Date']
  const lines = [head.join(',')]
  for (const row of rows) {
    const common = [row.dedicatedTo ?? '', row.intention, formatDate(row.firstChoiceDate), formatDate(row.secondChoiceDate), massRequestStatusText(row.status)]
    const line = memberView
      ? [...common.slice(0, 2), ...common.slice(2), formatDate(row.decidedAt), row.decisionReason ?? '']
      : [requesterKindText(row.requesterKind), row.familyName ?? '', row.requesterName, row.dedicatedTo ?? '', row.intention, row.email, row.mobile, row.churchName, formatDate(row.firstChoiceDate), formatDate(row.secondChoiceDate), massRequestStatusText(row.status), row.paymentAmount === null || row.paymentAmount === undefined ? '' : formatAmount(row.paymentAmount), formatDate(row.decidedAt), formatDate(row.requestedAt)]
    lines.push(line.map(cell).join(','))
  }
  return `${String.fromCharCode(0xfeff)}${lines.join('\r\n')}`
}
