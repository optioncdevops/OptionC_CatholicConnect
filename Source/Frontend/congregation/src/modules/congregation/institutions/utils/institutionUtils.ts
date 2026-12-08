import type { TableState } from '@app/components/dataTable'
import { isoYear, toInputDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  InstitutionDetail,
  InstitutionDetailTabKey,
  InstitutionFormValues,
  InstitutionInput,
  InstitutionLookupOption,
  InstitutionOwnerFields,
  InstitutionOwnerOption,
  InstitutionParishOption,
  InstitutionQuery,
} from '../types/Institution.types'
import { OWNER_CONGREGATION } from '../validators/Institution.validator'

/** The routes of the module (F-22: two segments, the id in `location.state`); `list` is the route of the menu entry (feature 8). */
export const INSTITUTION_PATHS = Object.freeze({
  list: '/institutions',
  add: '/add-institution',
  edit: '/edit-institution',
  detail: '/institution',
} as const)

/** The title of the list page (the menu entry). */
export const INSTITUTIONS_TITLE = 'Institutions'

/** The status filter of the list. */
export const STATUS_OPTIONS = Object.freeze([{ value: 'true', label: 'Active' }, { value: 'false', label: 'Closed' }] as const)

/** The status the list opens with. */
export const DEFAULT_STATUS = 'true'

/** The tabs of the Institution Details page, in order. */
export const INSTITUTION_DETAIL_TABS: readonly { key: InstitutionDetailTabKey; id: string; label: string }[] = Object.freeze([
  { key: 'profile', id: 'tabInstitutionProfile', label: 'Profile' },
  { key: 'parishes', id: 'tabInstitutionSupportingParishes', label: 'Supporting Parishes' },
  { key: 'administrators', id: 'tabInstitutionAdministrators', label: 'Administrators' },
])

/** The status text of a row: Active, or "Closed" with the year it closed. */
export const statusLabel = (isActive: boolean, closedOn: string | null): string => (isActive ? 'Active' : joinFilled(['Closed', idToText(isoYear(closedOn))], ' '))

/** The list query from the table state and the filters. */
export const toInstitutionQuery = (state: TableState, type: string | null, status: string | null): InstitutionQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  institutionTypeId: toPositiveInt(type),
  isActive: status === null ? undefined : status === 'true',
})

/** Lookup rows (types, or the owners: a presence shown by its diocese) as select options. */
export const toLookupOptions = (rows: readonly InstitutionLookupOption[]) => rows.map((row) => ({ value: String(row.id), label: row.name }))

/** The parishes of one diocese as select options ("Mission, Main Parish" for a mission parish); none until a diocese is known. */
export const toParishOptions = (rows: readonly InstitutionParishOption[], dioceseId: number | undefined) =>
  dioceseId === undefined ? [] : rows.filter((row) => row.dioceseId === dioceseId).map((row) => ({ value: String(row.id), label: joinFilled([row.name, row.detail]) }))

/** The diocese of a presence of the owners list, or `undefined`. */
export const dioceseOfPresence = (owners: readonly InstitutionOwnerOption[], presenceId: number | null | undefined): number | undefined =>
  owners.find((owner) => owner.id === presenceId)?.dioceseId

/** The empty Add Institution form (the only presence chosen when the congregation has exactly one). */
export const emptyInstitution = (owners: readonly InstitutionOwnerOption[]): InstitutionFormValues => ({
  sponsorPresenceId: owners.length === 1 ? idToText(owners[0]?.id) : '', name: '', code: '', institutionTypeId: '', locatedInParishId: '', establishedOn: '', adminFirstName: '', adminLastName: '', adminEmail: '',
})

/** The edit form from the API row. */
export const toInstitutionFormValues = (institution: InstitutionDetail): InstitutionFormValues => ({
  sponsorPresenceId: idToText(institution.sponsorPresenceId),
  name: institution.name,
  code: institution.code ?? '',
  institutionTypeId: idToText(institution.institutionTypeId),
  locatedInParishId: idToText(institution.locatedInParishId),
  establishedOn: toInputDate(institution.establishedOn),
  adminFirstName: '',
  adminLastName: '',
  adminEmail: '',
})

/** The owner fields the API saves (kind 3 Congregation, owned by the chosen presence). */
export const toOwnerFields = (values: InstitutionFormValues): InstitutionOwnerFields => ({
  name: values.name.trim(),
  code: emptyToUndefined(values.code) ?? null,
  institutionTypeId: toPositiveInt(values.institutionTypeId) ?? 0,
  sponsorKind: OWNER_CONGREGATION,
  sponsorPresenceId: toPositiveInt(values.sponsorPresenceId) ?? null,
  locatedInParishId: toPositiveInt(values.locatedInParishId) ?? null,
  catholicRecognitionOn: null,
  establishedOn: emptyToUndefined(values.establishedOn) ?? null,
})

/** The Add Institution body: the owner fields and the first Admin. */
export const toInstitutionInput = (values: InstitutionFormValues): InstitutionInput => ({
  ...toOwnerFields(values),
  adminFirstName: emptyToUndefined(values.adminFirstName) ?? null,
  adminLastName: emptyToUndefined(values.adminLastName) ?? null,
  adminEmail: emptyToUndefined(values.adminEmail) ?? null,
})

/** The institution id a page received in `location.state`, or `undefined`. */
export const institutionIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state) || typeof state.id !== 'number') return undefined
  return toPositiveInt(String(state.id))
}

/** The detail tab a page received in `location.state.tab`, or `undefined`. */
export const detailTabFromState = (state: unknown): InstitutionDetailTabKey | undefined => {
  if (typeof state !== 'object' || state === null || !('tab' in state)) return undefined
  return INSTITUTION_DETAIL_TABS.find((tab) => tab.key === state.tab)?.key
}
