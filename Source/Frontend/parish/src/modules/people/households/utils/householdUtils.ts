import type { TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { formatUsZip } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  Household, HouseholdEndReason, HouseholdFamilyRemoveInput, HouseholdFormValues, HouseholdHeadChangeInput, HouseholdInput, HouseholdOptions, HouseholdQuery,
  HouseholdUpdateInput,
} from '../types/Household.types'

/** The status filter of the grid: '' every household, '1' active, '0' inactive. */
export const HOUSEHOLD_STATUS_FILTERS: readonly { value: string; label: string }[] = Object.freeze([
  { value: '1', label: 'Active' },
  { value: '0', label: 'Inactive' },
])

/** The query of the grid from the table state and the status filter. */
export const toHouseholdQuery = (state: TableState, status: string): HouseholdQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  isActive: status === '' ? undefined : status === '1',
})

/** The tone of the status badge: green when active, grey when inactive. */
export const householdStatusTone = (isActive: boolean): BadgeTone => (isActive ? 'success' : 'neutral')

/** The label of the status badge. */
export const householdStatusLabel = (isActive: boolean): string => (isActive ? 'Active' : 'Inactive')

/** Delete and Deactivate are offered only for a household without families (owner request 2026-12-14, script 883); the server checks it again. */
export const canRetireHousehold = (familyCount: number): boolean => familyCount === 0

/** Why a family left the household, as the Association History shows it. */
export const householdEndReasonLabel = (reason: HouseholdEndReason | null): string =>
  reason === 1 ? 'Removed' : reason === 2 ? 'Family Transferred' : reason === 3 ? 'Family Deleted' : '-'

/** The address of the household on one line. */
export const householdAddress = (household: Household): string =>
  joinFilled([household.addressLine1, household.addressLine2, household.city, household.stateName, household.zipCode, household.countryName])

/** The id the edit and details screens received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const householdIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** A new household form: nothing typed, the country and state of the parish chosen, no head. */
export const emptyHousehold = (options?: HouseholdOptions): HouseholdFormValues => ({
  name: '', addressLine1: '', addressLine2: '', city: '', countryId: idToText(options?.setting.parishCountryId), stateId: idToText(options?.setting.parishStateId), zipCode: '', headMemberId: '',
})

/** Fills the edit form from the API row: a missing text is an empty field, the ids become text for the selects. */
export const toHouseholdFormValues = (household: Household): HouseholdFormValues => ({
  name: household.name,
  addressLine1: household.addressLine1,
  addressLine2: household.addressLine2 ?? '',
  city: household.city,
  countryId: idToText(household.countryId),
  stateId: idToText(household.stateId),
  zipCode: formatUsZip(household.zipCode),
  headMemberId: idToText(household.headMemberId),
})

/** The name and the address both calls send: the trimmed texts, the ids as numbers (a blank select is left out). */
const toHouseholdBaseInput = (v: HouseholdFormValues) => ({
  name: v.name.trim(),
  addressLine1: v.addressLine1.trim(),
  addressLine2: emptyToUndefined(v.addressLine2),
  city: v.city.trim(),
  stateId: toPositiveInt(v.stateId),
  zipCode: v.zipCode.trim(),
  countryId: toPositiveInt(v.countryId) ?? 0,
})

/** The body of an add: the name and address, the chosen families and the head. */
export const toHouseholdInput = (v: HouseholdFormValues, familyIds: number[]): HouseholdInput => ({
  ...toHouseholdBaseInput(v),
  familyIds,
  headMemberId: toPositiveInt(v.headMemberId) ?? 0,
})

/** The body of an update: the name and address plus the id (the families and the head change through their own actions). */
export const toHouseholdUpdateInput = (id: number, v: HouseholdFormValues): HouseholdUpdateInput => ({ ...toHouseholdBaseInput(v), id })

/** The body of Remove Family Association. */
export const toHouseholdFamilyRemoveInput = (householdId: number, familyId: number, reason: string): HouseholdFamilyRemoveInput => ({ householdId, familyId, reason: reason.trim() })

/** The body of Change Head Of Household. */
export const toHouseholdHeadChangeInput = (householdId: number, memberId: string): HouseholdHeadChangeInput => ({ householdId, memberId: toPositiveInt(memberId) ?? 0 })
