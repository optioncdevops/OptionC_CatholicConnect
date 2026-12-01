import type { TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { ApiError } from '@app/config/httpClient'
import { isoYear, toInputDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  InstitutionDetail,
  InstitutionDetailTabKey,
  InstitutionFormValues,
  InstitutionImportResult,
  InstitutionInput,
  InstitutionLookupOption,
  InstitutionOwnerFields,
  InstitutionParishOption,
  InstitutionQuery,
  InstitutionSponsorKind,
} from '../types/Institution.types'
import { OWNER_DIOCESE, OWNER_INDEPENDENT } from '../validators/Institution.validator'

/** The routes of the module (F-22: two segments, the id in `location.state`). */
export const INSTITUTION_PATHS = Object.freeze({
  list: '/institutions',
  add: '/add-institution',
  edit: '/edit-institution',
  detail: '/institution',
  import: '/import-institutions',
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

/** The owner kinds the diocese may give (decision IN3). */
export const OWNED_BY_OPTIONS = Object.freeze([
  { value: OWNER_DIOCESE, label: 'The Diocese' },
  { value: OWNER_INDEPENDENT, label: 'Independent Catholic' },
] as const)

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
export const toInstitutionQuery = (state: TableState, owner: string | null, type: string | null, status: string | null): InstitutionQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  sponsorKind: toPositiveInt(owner),
  institutionTypeId: toPositiveInt(type),
  isActive: status === null ? undefined : status === 'true',
})

/** Lookup rows as select options. */
export const toLookupOptions = (rows: readonly InstitutionLookupOption[]) => rows.map((row) => ({ value: String(row.id), label: row.name }))

/** Parishes as select options ("Mission, Main Parish" for a mission parish). */
export const toParishOptions = (rows: readonly InstitutionParishOption[]) => rows.map((row) => ({ value: String(row.id), label: joinFilled([row.name, row.detail]) }))

/** The empty Add Institution form. */
export const EMPTY_INSTITUTION: InstitutionFormValues = Object.freeze({
  sponsorKind: OWNER_DIOCESE, name: '', code: '', institutionTypeId: '', locatedInParishId: '', establishedOn: '', catholicRecognitionOn: '', adminFirstName: '', adminLastName: '', adminEmail: '',
})

/** The edit form from the API row. */
export const toInstitutionFormValues = (institution: InstitutionDetail): InstitutionFormValues => ({
  sponsorKind: String(institution.sponsorKind),
  name: institution.name,
  code: institution.code ?? '',
  institutionTypeId: idToText(institution.institutionTypeId),
  locatedInParishId: idToText(institution.locatedInParishId),
  establishedOn: toInputDate(institution.establishedOn),
  catholicRecognitionOn: toInputDate(institution.catholicRecognitionOn),
  adminFirstName: '',
  adminLastName: '',
  adminEmail: '',
})

/** The owner fields the API saves. */
export const toOwnerFields = (values: InstitutionFormValues): InstitutionOwnerFields => ({
  name: values.name.trim(),
  code: emptyToUndefined(values.code) ?? null,
  institutionTypeId: toPositiveInt(values.institutionTypeId) ?? 0,
  sponsorKind: toPositiveInt(values.sponsorKind) ?? 0,
  locatedInParishId: toPositiveInt(values.locatedInParishId) ?? null,
  catholicRecognitionOn: values.sponsorKind === OWNER_INDEPENDENT ? emptyToUndefined(values.catholicRecognitionOn) ?? null : null,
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

/** The steps of the import page (prototype page 5). */
export const INSTITUTION_IMPORT_STEPS = Object.freeze(['Download Template', 'Upload Workbook', 'Check The Rows', 'Confirm Or Discard'] as const)

/** The name the downloaded template is saved under. */
export const INSTITUTION_IMPORT_TEMPLATE_FILE_NAME = 'InstitutionsTemplate.xlsx'

/** The check a refused confirm answer carries (a 422 holds the same shape in its `resultData`), or `undefined`. */
export const importResultFromError = (error: unknown): InstitutionImportResult | undefined => {
  if (!(error instanceof ApiError) || typeof error.body !== 'object' || error.body === null || !('resultData' in error.body)) return undefined
  const { resultData } = error.body
  if (typeof resultData !== 'object' || resultData === null || !('rows' in resultData) || !('messages' in resultData)) return undefined
  return Array.isArray(resultData.rows) && Array.isArray(resultData.messages) ? (resultData as InstitutionImportResult) : undefined
}
