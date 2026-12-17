import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { isoYear, toInputDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  InstitutionDetail,
  InstitutionDetailTabKey,
  InstitutionFormValues,
  InstitutionInput,
  InstitutionListState,
  InstitutionLookupOption,
  InstitutionOptions,
  InstitutionOwnerFields,
  InstitutionOwnerOption,
  InstitutionParishOption,
  InstitutionParishRelation,
  InstitutionQuery,
  InstitutionSponsorKind,
} from '../types/Institution.types'
import { OWNER_PARISH } from '../validators/Institution.validator'

/** The routes of the module (F-22: two segments, the id in `location.state`). */
export const INSTITUTION_PATHS = Object.freeze({
  list: '/institutions',
  add: '/add-institution',
  edit: '/edit-institution',
  detail: '/institution',
} as const)

/** The title of the list page (the menu entry). */
export const INSTITUTIONS_TITLE = 'Institutions'

/** The owner kinds as the list shows and filters them. */
export const OWNER_KIND_OPTIONS = Object.freeze([
  { value: '1', label: 'Diocese' },
  { value: '2', label: 'Parish' },
  { value: '3', label: 'Congregation' },
  { value: '4', label: 'Independent Catholic' },
] as const)

/** The tabs of the list (`ParishRelation` of the query), in order: owned by the parish or a mission, located in it, supported by it. */
export const INSTITUTION_LIST_TABS: readonly { key: string; id: string; label: string; relation: InstitutionParishRelation }[] = Object.freeze([
  { key: 'owned', id: 'tabInstitutionsOwned', label: 'Owned', relation: 1 },
  { key: 'liesIn', id: 'tabInstitutionsLiesIn', label: 'Lies In', relation: 2 },
  { key: 'supported', id: 'tabInstitutionsSupported', label: 'Supported', relation: 3 },
])

/** The tab the list opens with. */
export const DEFAULT_LIST_TAB = 'owned'

/** The `ParishRelation` of a list tab (Owned when the key is unknown). */
export const relationOfTab = (key: string): InstitutionParishRelation => INSTITUTION_LIST_TABS.find((tab) => tab.key === key)?.relation ?? 1

/** The status filter of the list. */
export const STATUS_OPTIONS = Object.freeze([{ value: 'true', label: 'Active' }, { value: 'false', label: 'Closed' }] as const)

/** The status the list opens with (the prototype: "Status: Active"). */
export const DEFAULT_STATUS = 'true'

/** The tabs of the Institution Details page, in order. */
export const INSTITUTION_DETAIL_TABS: readonly { key: InstitutionDetailTabKey; id: string; label: string }[] = Object.freeze([
  { key: 'profile', id: 'tabInstitutionProfile', label: 'Profile' },
  { key: 'parishes', id: 'tabInstitutionSupportingParishes', label: 'Supporting Parishes' },
  { key: 'administrators', id: 'tabInstitutionAdministrators', label: 'Administrators' },
])

/** The badge tone of each owner kind. */
const OWNER_TONE: Readonly<Record<InstitutionSponsorKind, BadgeTone>> = { 1: 'primary', 2: 'info', 3: 'warning', 4: 'neutral' }

/** The badge tone of an owner kind. */
export const ownerTone = (kind: InstitutionSponsorKind): BadgeTone => OWNER_TONE[kind]

/** The label of an owner kind ("Parish · St. Joseph" for a parish or congregation owner). */
export const ownerLabel = (kind: InstitutionSponsorKind, ownerName: string | null): string => {
  const label = OWNER_KIND_OPTIONS.find((option) => option.value === String(kind))?.label ?? ''
  return kind === 2 || kind === 3 ? joinFilled([label, ownerName], ' · ') : label
}

/** The status text of a row: Active, or "Closed" with the year it closed. */
export const statusLabel = (isActive: boolean, closedOn: string | null): string => (isActive ? 'Active' : joinFilled(['Closed', idToText(isoYear(closedOn))], ' '))

/** The list query from the table state and the filters. */
export const toInstitutionQuery = (state: TableState, relation: InstitutionParishRelation, type: string | null, status: string | null): InstitutionQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  parishRelation: relation,
  institutionTypeId: toPositiveInt(type),
  isActive: status === null ? undefined : status === 'true',
})

/** Lookup rows as select options. */
export const toLookupOptions = (rows: readonly InstitutionLookupOption[]) => rows.map((row) => ({ value: String(row.id), label: row.name }))

/**
 * Parishes as select options, without the mission parishes (a row with its main parish in `detail`; owner decision: no mission parish in the Parish app). `keepId`, the
 * stored value of an edit, stays a choice even when it is a mission parish, so the select still shows it and the save sends it unchanged.
 */
export const toParishOptions = (rows: readonly InstitutionParishOption[], keepId?: number | null) =>
  rows.filter((row) => !row.detail || row.id === keepId).map((row) => ({ value: String(row.id), label: row.name }))

/**
 * The owners of Owned By: the parish itself. The API answers the parish and its mission parishes (decision IN24) without a kind, so a mission is known by its main
 * parish in `parishes` and left out (owner decision: no mission parish in the Parish app). `keepId`, the stored owner of an edit, stays a choice even when it is a
 * mission parish, so the edit still validates and saves its owner unchanged.
 */
export const parishOwners = (options: Pick<InstitutionOptions, 'owners' | 'parishes'>, keepId?: number | null): InstitutionOwnerOption[] => {
  const missionIds = new Set(options.parishes.filter((parish) => parish.detail).map((parish) => parish.id))
  return options.owners.filter((owner) => !missionIds.has(owner.id) || owner.id === keepId)
}

/** The empty Add Institution form; the owner is preset when there is one owner to choose (the parish itself). */
export const emptyInstitution = (owners: readonly InstitutionLookupOption[]): InstitutionFormValues => ({
  sponsorParishId: owners.length === 1 ? idToText(owners[0]?.id) : '', name: '', code: '', institutionTypeId: '', locatedInParishId: '', establishedOn: '', adminFirstName: '', adminLastName: '', adminEmail: '',
})

/** The edit form from the API row. */
export const toInstitutionFormValues = (institution: InstitutionDetail): InstitutionFormValues => ({
  sponsorParishId: idToText(institution.sponsorParishId),
  name: institution.name,
  code: institution.code ?? '',
  institutionTypeId: idToText(institution.institutionTypeId),
  locatedInParishId: idToText(institution.locatedInParishId),
  establishedOn: toInputDate(institution.establishedOn),
  adminFirstName: '',
  adminLastName: '',
  adminEmail: '',
})

/** The owner fields the API saves. */
export const toOwnerFields = (values: InstitutionFormValues): InstitutionOwnerFields => ({
  name: values.name.trim(),
  code: emptyToUndefined(values.code) ?? null,
  institutionTypeId: toPositiveInt(values.institutionTypeId) ?? 0,
  sponsorKind: OWNER_PARISH,
  sponsorParishId: toPositiveInt(values.sponsorParishId) ?? null,
  locatedInParishId: toPositiveInt(values.locatedInParishId) ?? null,
  establishedOn: emptyToUndefined(values.establishedOn) ?? null,
})

/** The Add Institution body: the owner fields and the first Admin. */
export const toInstitutionInput = (values: InstitutionFormValues): InstitutionInput => ({
  ...toOwnerFields(values),
  adminFirstName: emptyToUndefined(values.adminFirstName) ?? null,
  adminLastName: emptyToUndefined(values.adminLastName) ?? null,
  adminEmail: emptyToUndefined(values.adminEmail) ?? null,
})

/** Where the list was left (tab, filters, page, sort and search), as the list gave it to the page it opened; the first view of the list when there is none. */
export const institutionListStateFrom = (state: unknown): InstitutionListState => {
  const list = typeof state === 'object' && state !== null && 'list' in state ? state.list : undefined
  return typeof list === 'object' && list !== null && 'table' in list ? (list as InstitutionListState) : { tab: DEFAULT_LIST_TAB, type: null, status: DEFAULT_STATUS, table: INITIAL_TABLE_STATE }
}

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
