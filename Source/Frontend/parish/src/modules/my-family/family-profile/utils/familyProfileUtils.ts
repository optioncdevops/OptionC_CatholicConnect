import type { BadgeTone } from '@app/components/ui'
import { joinFilled } from '@app/utilities/valueConvert'
import type { FamilyProfileFamily } from '../types/FamilyProfile.types'

/** The family address on one line: the address lines, the city, the state with the zip code, the country. */
export const familyProfileAddress = (family: FamilyProfileFamily): string =>
  joinFilled([family.addressLine1, family.addressLine2, family.city, joinFilled([family.stateName, family.zipCode], ' '), family.countryName])

/** The tone of a status badge: green when active, grey when inactive. */
export const familyProfileStatusTone = (isActive: boolean): BadgeTone => (isActive ? 'success' : 'neutral')
