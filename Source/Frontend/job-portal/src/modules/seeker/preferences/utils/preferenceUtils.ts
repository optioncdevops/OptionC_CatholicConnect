import type { FieldOption } from '@app/components/formControls'
import { emptyToUndefined, idToText, intToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { PreferenceOption, PreferencePlace, PreferencePlaceQuery, PreferencesFormValues, PreferencesInput, SeekerPreferences } from '../types/Preference.types'
import { PLACE_KIND, PLACE_KIND_OPTIONS, PREFERENCE_LIMITS } from '../validators/Preference.validator'

/** The options of a lookup multi-select. */
export const lookupOptions = (items: readonly PreferenceOption[]): FieldOption[] => items.map((item) => ({ value: idToText(item.id), label: item.name }))

/** The ids of a multi-select as numbers, each once (a value that is not a positive whole number is left out). */
const toIds = (values: readonly string[]): number[] =>
  [...new Set(values.flatMap((value) => {
    const id = toPositiveInt(value)
    return id === undefined ? [] : [id]
  }))]

/** An empty form (before the preferences are read). */
export const emptyPreferences = (): PreferencesFormValues => ({ employmentTypeIds: [], workplaceTypeIds: [], places: [], openToWork: false })

/** The form from the API's answer; Open to Work stays off for an account that is not adult. */
export const toPreferencesFormValues = (p: SeekerPreferences): PreferencesFormValues => ({
  employmentTypeIds: p.employmentTypeIds.map(idToText),
  workplaceTypeIds: p.workplaceTypeIds.map(idToText),
  places: p.places.map((place) => ({ ...place })),
  openToWork: p.isAdult && p.openToWork,
})

/** The body of the save: the ids as numbers, the places by kind and id, Open to Work only for an adult account. */
export const toPreferencesInput = (v: PreferencesFormValues, isAdult: boolean): PreferencesInput => ({
  employmentTypeIds: toIds(v.employmentTypeIds),
  workplaceTypeIds: toIds(v.workplaceTypeIds),
  places: v.places.map((place) => ({ kind: place.kind, id: place.id })),
  openToWork: isAdult && v.openToWork,
})

//#region Places
/** The word of a place kind as the page shows it (`Diocese`, `Deanery`, `Parish`). */
export const placeKindName = (kind: number): string => PLACE_KIND_OPTIONS.find((option) => option.value === idToText(kind))?.label ?? ''

/** The key of a place from its kind and id (`Parish12`, `Deanery5`): the row id of the chosen list and the value of the pickers (rule F-20). */
export const placeKey = (place: Pick<PreferencePlace, 'kind' | 'id'>): string => `${placeKindName(place.kind)}${intToText(place.id)}`

/** The text of a place in a picker: its name and, when it has one, its deanery or diocese (`St. Mary (North Deanery, Diocese Of X)`). */
const placeLabel = (place: PreferencePlace): string => (place.parentName ? `${place.name} (${place.parentName})` : place.name)

/** The placeholder of the place select for each kind. */
const PLACE_PLACEHOLDERS: Readonly<Record<number, string>> = Object.freeze({
  [PLACE_KIND.diocese]: 'Select diocese', [PLACE_KIND.deanery]: 'Select deanery', [PLACE_KIND.parish]: 'Select parish',
})

/** The placeholder of the place select for a kind (`Select parish`). */
export const placePlaceholder = (kind: number): string => PLACE_PLACEHOLDERS[kind] ?? ''

/** The query of a place search: the first places of a kind by name that start with the search, within a diocese when one is given (deaneries and parishes only). */
export const toPlaceQuery = (placeKind: number, search: string, dioceseId?: number): PreferencePlaceQuery => ({
  placeKind, search: emptyToUndefined(search), dioceseId: placeKind === PLACE_KIND.diocese ? undefined : dioceseId, pageNumber: 1, pageSize: PREFERENCE_LIMITS.pickerSize,
})

/** The options of a place picker; a place already chosen is shown disabled. */
export const placeOptions = (rows: readonly PreferencePlace[], chosen: readonly PreferencePlace[]): FieldOption[] => {
  const taken = new Set(chosen.map(placeKey))
  return rows.map((row) => ({ value: placeKey(row), label: placeLabel(row), disabled: taken.has(placeKey(row)) }))
}

/** The message of a whole-list rule of a form error: its own message, else its `root` message (react-hook-form arrays). */
export const arrayErrorMessage = (error: unknown): string | undefined => {
  if (typeof error !== 'object' || error === null) return undefined
  if ('message' in error && typeof error.message === 'string' && error.message !== '') return error.message
  if (!('root' in error) || typeof error.root !== 'object' || error.root === null || !('message' in error.root)) return undefined
  return typeof error.root.message === 'string' ? error.root.message : undefined
}
//#endregion
