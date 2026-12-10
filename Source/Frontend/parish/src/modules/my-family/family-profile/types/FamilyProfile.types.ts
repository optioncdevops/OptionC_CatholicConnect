/** The family part of the Family Profile (`FamilyProfile/GetMyFamilyProfile`, `family`). */
export interface FamilyProfileFamily {
  id: number
  code: string
  name: string
  parishName: string
  dioceseName: string | null
  missionParishName: string | null
  addressLine1: string
  addressLine2: string | null
  city: string
  stateName: string | null
  zipCode: string
  countryName: string | null
  homePhone: string
  email: string
  /** ISO date. */
  registeredOn: string
  isActive: boolean
  headMemberId: number | null
  headName: string | null
  ownMemberId: number
  isOwnHead: boolean
  /** The household the family belongs to (script 852, owner decision F20), or null when it belongs to none. */
  householdCode: string | null
  householdName: string | null
  /** The Head of Household, or null when the household has no valid head. */
  householdHeadName: string | null
}

/** One member of the Family Profile (`members`, the head first). `email`, `mobile` and `dateOfBirth` are filled for the signed-in member only (owner decision F16). */
export interface FamilyProfileMember {
  id: number
  fullName: string
  relationshipName: string
  isHead: boolean
  isSelf: boolean
  isActive: boolean
  email: string | null
  mobile: string | null
  /** ISO date, the signed-in member only. */
  dateOfBirth: string | null
}

/** The Family Profile of the Member Portal: the signed-in member's own family, read only. */
export interface FamilyProfile {
  family: FamilyProfileFamily
  members: FamilyProfileMember[]
}
