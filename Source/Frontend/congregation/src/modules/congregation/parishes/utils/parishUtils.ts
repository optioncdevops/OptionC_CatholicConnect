import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { ParishOption, ParishPresenceOption, ParishProposalFormValues, ParishProposalInput, ParishQuery } from '../types/Parish.types'

/** The routes of the module (rule F-22). */
export const PARISH_PATHS = Object.freeze({
  list: '/parishes',
  propose: '/propose-parish',
} as const)

/** The link kinds of a parish link (`dbo.CongregationParish.LinkKind`); Entrusted is offered to a men's congregation only (RC13). */
export const LINK_KIND_OPTIONS = Object.freeze([{ value: '1', label: 'Serves In' }, { value: '2', label: 'Entrusted' }] as const)

/** The men's congregation type (1 Men, 2 Women). */
const CONGREGATION_TYPE_MEN = 1

/** The link kinds a congregation of the type may propose. */
export const linkKindOptions = (congregationType: number | undefined) =>
  congregationType === CONGREGATION_TYPE_MEN ? [...LINK_KIND_OPTIONS] : LINK_KIND_OPTIONS.filter((option) => option.value === '1')

/** The status filter of the list (1 current, 2 ended). */
export const PARISH_STATUS_OPTIONS = Object.freeze([{ value: '1', label: 'Current' }, { value: '2', label: 'Ended' }] as const)

/** The approval of a portal proposal (RC19: 1 Pending, 2 Approved, 3 Declined). */
export const APPROVAL_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Pending' },
  { value: '2', label: 'Approved' },
  { value: '3', label: 'Declined' },
] as const)

/** The badge tone of an approval. */
export const approvalStatusTone = (status: number | null): 'warning' | 'success' | 'danger' | 'neutral' => (status === 1 ? 'warning' : status === 2 ? 'success' : status === 3 ? 'danger' : 'neutral')

/** The text of a code ('' for a code the list does not know). */
export const statusText = (options: readonly { value: string; label: string }[], code: number | null): string => options.find((option) => option.value === String(code))?.label ?? ''

/** Parishes as select options ("Name, City"). */
export const toParishOptions = (parishes: readonly ParishOption[]) => parishes.map((parish) => ({ value: String(parish.id), label: joinFilled([parish.name, parish.city]) }))

/** Presences as select options (the diocese name). */
export const toPresenceOptions = (presences: readonly ParishPresenceOption[]) => presences.map((presence) => ({ value: String(presence.id), label: presence.dioceseName }))

/** The query of the list. */
export const toParishQuery = (state: TableState, presenceId: string | null, linkKind: string | null, status: string | null, approval: string | null): ParishQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  presenceId: toPositiveInt(presenceId),
  linkKind: toPositiveInt(linkKind),
  status: toPositiveInt(status),
  approvalStatus: toPositiveInt(approval),
})

/** The empty Propose Parish form (Serves In). */
export const EMPTY_PROPOSAL: ParishProposalFormValues = Object.freeze({ presenceId: '', parishId: '', linkKind: '1', startedOn: '', notes: '' })

/** The body of a proposal. */
export const toProposalInput = (values: ParishProposalFormValues): ParishProposalInput => ({
  presenceId: toPositiveInt(values.presenceId) ?? 0,
  parishId: toPositiveInt(values.parishId) ?? 0,
  linkKind: toPositiveInt(values.linkKind) ?? 1,
  startedOn: values.startedOn,
  notes: emptyToUndefined(values.notes) ?? null,
})
