import type { BadgeTone } from '@app/components/ui'
import { joinFilled } from '@app/utilities/valueConvert'
import type { MyHousehold, MyHouseholdMember } from '../types/MyHousehold.types'

/** The tone of a status badge: green when active, grey when inactive. */
export const myHouseholdStatusTone = (isActive: boolean): BadgeTone => (isActive ? 'success' : 'neutral')

/** The text of a status badge. */
export const myHouseholdStatusLabel = (isActive: boolean): string => (isActive ? 'Active' : 'Inactive')

/** The household address on one line: the address lines, the city, the state with the zip code, the country. */
export const myHouseholdAddress = (household: MyHousehold): string =>
  joinFilled([household.addressLine1, household.addressLine2, household.city, joinFilled([household.stateName, household.zipCode], ' '), household.countryName])

/** A count with its noun ("1 Family", "3 Families", "1 Member", "4 Members"). */
export const countLabel = (count: number, one: string, many: string): string => `${String(count)} ${count === 1 ? one : many}`

/** The members of one family of the household, in the order the API sent them (the Head of Family first). */
export const membersOfFamily = (members: readonly MyHouseholdMember[], familyId: number): MyHouseholdMember[] =>
  members.filter((member) => member.familyId === familyId)
