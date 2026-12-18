import { flagToBoolean, toArray, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { LegacySchoolGroupDetails, LegacySchoolGroupList, LegacySelectOption, SchoolGroup, SchoolGroupDetails, SchoolGroupFormValues, SchoolGroupInput, SchoolGroupOption } from '../types/SchoolGroup.types'

/** The routes of the School Group pages (rule F-22): the edit identity travels in `location.state`. */
export const SCHOOL_GROUP_PATHS = Object.freeze({ list: '/school-groups', add: '/add-school-group', edit: '/edit-school-group' } as const)

/** The page title of the form (the title of its toasts). */
export const SCHOOL_GROUP_TITLE = 'School Group Details'

/** The page title of the list (the legacy card title; the title of its toasts). */
export const SCHOOL_GROUP_LIST_TITLE = 'School Group List'

/** The id of the edit page, from `location.state` (`{ id }`). */
export const schoolGroupIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** An empty form. */
export const emptySchoolGroup = (): SchoolGroupFormValues => ({ name: '', schools: [], members: [] })

/** The groups of the legacy answer, by name (the legacy procedure does not sort). */
export const toSchoolGroups = (data: LegacySchoolGroupList | unknown[] | null | undefined): SchoolGroup[] => {
  const page = data && !Array.isArray(data) ? data : undefined
  return toArray(page?.SchoolGroups?.SchoolGroup)
    .map((group) => ({ id: toPositiveInt(group.ID) ?? 0, name: group.Name ?? '', schoolCount: toNumberOrUndefined(group.SchoolCount) ?? 0 }))
    .sort((a, b) => a.name.localeCompare(b.name))
}

/**
 * The options of a legacy select. An option without a label (a school without a city, a user without a name) is kept with a fallback label:
 * the legacy page dropped it, so it could never be chosen.
 */
const toOptions = (options: LegacySelectOption | LegacySelectOption[] | undefined, fallback: string): SchoolGroupOption[] =>
  toArray(options).filter((option) => toPositiveInt(option.Value) !== undefined).map((option) => ({ value: option.Value ?? '', label: (option.Display ?? '').trim() || `${fallback} ${option.Value ?? ''}` }))

/** The values to preselect: the options the legacy answer marks as chosen. */
const selectedValues = (options: LegacySelectOption | LegacySelectOption[] | undefined): string[] =>
  toArray(options).filter((option) => flagToBoolean(option.IsSelected) && toPositiveInt(option.Value) !== undefined).map((option) => option.Value ?? '')

/** The add or edit page from the legacy answer. */
export const toSchoolGroupDetails = (data: LegacySchoolGroupDetails | null | undefined): SchoolGroupDetails => ({
  found: toPositiveInt(data?.SchoolGroup?.ID) !== undefined,
  values: { name: data?.SchoolGroup?.Name ?? '', schools: selectedValues(data?.Schools?.SelectOption), members: selectedValues(data?.Members?.SelectOption) },
  schoolOptions: toOptions(data?.Schools?.SelectOption, 'School'),
  memberOptions: toOptions(data?.Members?.SelectOption, 'User'),
})

/** The body of the legacy save from the form (the id is 0 for a new group). */
export const toInput = (values: SchoolGroupFormValues, id: number | undefined): SchoolGroupInput => ({ schoolGroupId: id ?? 0, name: values.name.trim(), schools: values.schools, members: values.members })
