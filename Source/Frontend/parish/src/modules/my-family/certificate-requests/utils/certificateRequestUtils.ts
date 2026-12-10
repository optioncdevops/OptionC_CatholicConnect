import type { TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { CertificateEntry, CertificateItemStatus, CertificateRequestFormValues, CertificateRequestInput, CertificateRequestQuery, CertificateResubmitInput } from '../types/CertificateRequest.types'

/** The status filter of the grid: '' every status, else the status number. */
export const CERTIFICATE_STATUS_FILTERS: readonly { value: string; label: string }[] = Object.freeze([
  { value: '1', label: 'Pending' },
  { value: '2', label: 'Approved' },
  { value: '3', label: 'Rejected' },
  { value: '4', label: 'Already Downloaded' },
  { value: '5', label: 'Canceled' },
  { value: '6', label: 'Returned For Correction' },
])

/** The statuses as numbers, to read a filter value. */
const STATUSES: readonly CertificateItemStatus[] = [1, 2, 3, 4, 5, 6]

/** The query of the grid from the table state and the status filter. */
export const toCertificateRequestQuery = (state: TableState, status: string): CertificateRequestQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  status: STATUSES.find((value) => value === toPositiveInt(status)),
})

/** The tone of the status badge. */
export const certificateStatusTone = (status: CertificateItemStatus): BadgeTone =>
  status === 1 || status === 6 ? 'warning' : status === 2 ? 'success' : status === 3 ? 'danger' : status === 4 ? 'info' : 'neutral'

/** The label of the status badge ("Viewed" reads "Already Downloaded" to the member, decision F9). */
export const certificateStatusLabel = (status: CertificateItemStatus): string =>
  status === 1 ? 'Pending' : status === 2 ? 'Approved' : status === 3 ? 'Rejected' : status === 4 ? 'Already Downloaded' : status === 6 ? 'Returned For Correction' : 'Canceled'

/** The label of a history action. */
export const certificateHistoryActionLabel = (action: number): string =>
  ['', 'Requested', 'Approved', 'Rejected', 'Viewed', 'Reissued', 'Canceled', 'View Released', 'Returned For Correction', 'Resubmitted'][action] ?? '-'

/** The row id of an entry of the New Request table (kind and entry: a marriage shows once per spouse of the family). */
export const certificateEntryRowId = (entry: CertificateEntry): string => `${String(entry.kind)}-${String(entry.entryId)}-${String(entry.memberId)}`

/** The empty New Request form. */
export const EMPTY_CERTIFICATE_REQUEST: CertificateRequestFormValues = Object.freeze({ purpose: '', remarks: '' })

/** The request the API expects from the form and the chosen entries (each kind and entry once). */
export const toCertificateRequestInput = (values: CertificateRequestFormValues, entries: readonly CertificateEntry[]): CertificateRequestInput => ({
  purpose: values.purpose.trim(),
  remarks: emptyToUndefined(values.remarks.trim()),
  items: [...new Map(entries.map((entry) => [`${String(entry.kind)}-${String(entry.entryId)}`, { kind: entry.kind, entryId: entry.entryId }])).values()],
})

/** The resubmit the API expects from the correction form (blank remarks are left out). */
export const toCertificateResubmitInput = (itemId: number, values: CertificateRequestFormValues): CertificateResubmitInput => ({
  itemId,
  purpose: values.purpose.trim(),
  remarks: emptyToUndefined(values.remarks.trim()),
})
