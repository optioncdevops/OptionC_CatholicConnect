import { idToText, joinFilled } from '@app/utilities/valueConvert'
import type { InstitutionDetail, InstitutionOption } from '../types/Institution.types'

/** The routes of the institution screens (rule F-22): the list and the read-only details page (the id in `location.state`). */
export const INSTITUTION_PATHS = Object.freeze({
  list: '/institutions',
  view: '/view-institution',
} as const)

/** The status filter values: the API's `isActive` (`'1'` Active, `'0'` Closed). */
export const INSTITUTION_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Active' },
  { value: '0', label: 'Closed' },
] as const)

/** The status filter as the API's `isActive`, or `undefined` for both. */
export const statusFilterValue = (value: string | null): boolean | undefined => (value === '1' ? true : value === '0' ? false : undefined)

/** The status of an institution as text. */
export const institutionStatusLabel = (isActive: boolean): string => (isActive ? 'Active' : 'Closed')

/** The API's choices as select options. */
export const toSelectOptions = (items: readonly InstitutionOption[] | undefined) => (items ?? []).map((item) => ({ value: idToText(item.id), label: item.name }))

/** The head as "Name (Job Role)", or '' when there is none. */
export const headLabel = (name: string | null, jobRole: string | null): string => (name ? (jobRole ? `${name} (${jobRole})` : name) : '')

/** The address of an institution in one line. */
export const addressLine = (item: InstitutionDetail): string => joinFilled([item.addressLine1, item.addressLine2, item.city, item.stateName, item.zipCode, item.countryName])

/** The id the details page received in `location.state`, or `undefined` when there is none or it is not a positive whole number. */
export const institutionIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  const { id } = state
  return typeof id === 'number' && Number.isSafeInteger(id) && id > 0 ? id : undefined
}
