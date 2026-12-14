/** The household of the signed-in member's family (`MyHousehold/GetMyHousehold`, script 882); the API answers no data when the family is in none. */
export interface MyHousehold {
  id: number
  code: string | null
  name: string
  /** The Head of Household ("Last, First"), or null when the household has no valid head. */
  headName: string | null
  headFamilyName: string | null
  addressLine1: string
  addressLine2: string | null
  city: string
  stateName: string | null
  zipCode: string
  countryName: string | null
  isActive: boolean
  /** ISO date, or null. */
  inactiveOn: string | null
  /** ISO date the member's family joined the household. */
  joinedOn: string | null
  familyCount: number
  memberCount: number
  /** The signed-in member is the Head of Household. */
  isHead: boolean
}

/** One current family of the household (`MyHousehold/GetMyHouseholdFamilies`, `families`, the head's own first). */
export interface MyHouseholdFamily {
  id: number
  code: string | null
  name: string
  /** The Head of Family ("Last, First"), or null. */
  headName: string | null
  memberCount: number
  isActive: boolean
  /** ISO date the family joined the household. */
  joinedOn: string | null
  /** The Head of Household's own family. */
  isOwnFamily: boolean
}

/** One member of a family of the household (`members`): only the name, the relationship, the head flags and the status. */
export interface MyHouseholdMember {
  id: number
  familyId: number
  fullName: string
  relationshipName: string
  isFamilyHead: boolean
  isHouseholdHead: boolean
  isActive: boolean
}

/** The families of the household and their members, for the Head of Household (`MyHousehold/GetMyHouseholdFamilies`). */
export interface MyHouseholdFamilies {
  isHead: boolean
  families: MyHouseholdFamily[]
  members: MyHouseholdMember[]
}
