import type { TableState } from '@app/components/dataTable'
import { ApiError } from '@app/config/httpClient'
import { isoDatePart, todayIsoDate } from '@app/utilities/dateFormat'
import { formatPhoneDisplay } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import { fromStoredLandline, landlineText } from '../../diocese/utils/landlineStorage'
import { LANDLINE_DEFAULT_COUNTRY_CODE } from '../../diocese/validators/Diocese.validator'
import type { Vicariate, VicariateFormValues, VicariateImportResult, VicariateInput, VicariateLookup, VicariateParishInput, VicariateParishOption, VicariateParishQuery } from '../types/Vicariate.types'

/** A phone as the masked field shows it, shaped from the stored value (see `formatPhoneDisplay`). */
/** A phone as the masked field shows it: `(555) 123-4567` for ten digits (the mask is applied only while typing, so a stored value is shaped here), else as stored. */
const toPhoneFieldValue = formatPhoneDisplay

/** The routes of the vicariate screens (rule F-22): the list, and the add and edit form (the id travels in `location.state`). */
export const VICARIATE_PATHS = Object.freeze({
  list: '/vicariates',
  add: '/add-vicariate',
  edit: '/edit-vicariate',
  import: '/import-vicariate',
} as const)

/** The routes of the parish screens the vicariate form opens from its parish grid (the parish module owns them). */
export const VICARIATE_PARISH_PATHS = Object.freeze({ list: '/parishes', edit: '/edit-parish' } as const)

/** The id an edit screen received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const vicariateIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The list query of the vicariate grid from the table state: the page, the sort and the search. */
export const toVicariateQuery = (state: TableState) => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of the parish grid of one vicariate from the table state. */
export const toVicariateParishQuery = (state: TableState, vicariateId: number): VicariateParishQuery => ({ ...toVicariateQuery(state), vicariateId })

/** The vicars of the form as select options (the id as text). */
export const toVicarOptions = (vicars: readonly VicariateLookup[]) => vicars.map((vicar) => ({ value: idToText(vicar.id), label: vicar.name }))

/** A new form starts with today's dates, as the legacy form did. */
export const emptyVicariate = (): VicariateFormValues => ({
  code: '', name: '', vicarId: '', startedOn: todayIsoDate(), establishedOn: todayIsoDate(), mobile: '', landlineCountryCode: LANDLINE_DEFAULT_COUNTRY_CODE, landline: '', email: '', notes: '',
})

/** Fills the edit form from the API record: a missing text is an empty field, the vicar id becomes text, the dates `yyyy-MM-dd`. */
export const toFormValues = (vicariate: Vicariate): VicariateFormValues => ({
  code: vicariate.code,
  name: vicariate.name,
  vicarId: idToText(vicariate.vicarId),
  startedOn: isoDatePart(vicariate.startedOn),
  establishedOn: isoDatePart(vicariate.establishedOn),
  mobile: toPhoneFieldValue(vicariate.mobile),
  landlineCountryCode: fromStoredLandline(vicariate.landline).code,
  landline: fromStoredLandline(vicariate.landline).number,
  email: vicariate.email,
  notes: vicariate.notes ?? '',
})

/** The body of an add or update call; the code is sent only on an add (an update never changes it). */
export const toInput = (v: VicariateFormValues, isNew: boolean): VicariateInput => ({
  name: v.name.trim(),
  vicarId: toPositiveInt(v.vicarId) ?? null,
  startedOn: v.startedOn,
  establishedOn: v.establishedOn,
  mobile: v.mobile.trim(),
  landline: emptyToUndefined(landlineText(v.landlineCountryCode, v.landline)) ?? null,
  email: v.email.trim(),
  notes: emptyToUndefined(v.notes) ?? null,
  ...(isNew ? { code: emptyToUndefined(v.code) ?? null } : {}),
})

/** The body of "Add Parish To The Vicariate" from the rows chosen in the dialog. */
export const toVicariateParishInput = (vicariateId: number, parishes: readonly VicariateParishOption[]): VicariateParishInput => ({ vicariateId, parishIds: parishes.map((parish) => parish.id) })

/** The pastor of a parish of the picker (`-` when it has none). */
export const parishPastorName = (parish: VicariateParishOption): string => joinFilled([parish.pastorName])

/** The steps of the import page, in order (the legacy wording). */
export const VICARIATE_IMPORT_STEPS = Object.freeze(['Download Template', 'Upload Data', 'Validate Data', 'Save Data'] as const)

/** The name the downloaded import template is saved under. */
export const VICARIATE_IMPORT_TEMPLATE_FILE_NAME = 'DeaneryTemplate.xlsx'

/** The validation result a refused import answer carries (a 422 holds the same shape as the validation in its `resultData`), or `undefined` when the failure holds none. */
export const importResultFromError = (error: unknown): VicariateImportResult | undefined => {
  if (!(error instanceof ApiError) || typeof error.body !== 'object' || error.body === null || !('resultData' in error.body)) return undefined
  const { resultData } = error.body
  if (typeof resultData !== 'object' || resultData === null || !('rows' in resultData) || !('errors' in resultData)) return undefined
  return Array.isArray(resultData.rows) && Array.isArray(resultData.errors) ? (resultData as VicariateImportResult) : undefined
}