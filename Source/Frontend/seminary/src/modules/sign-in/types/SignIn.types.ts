import type { MenuEntry } from '@app/types/session'

/** The values of the sign-in form. */
export interface SignInValues {
  email: string
  password: string
}

/** A seminary the person may work in (`SeminaryChoiceResult`: the Choose Seminary cards and the seminary switcher). */
export interface SeminaryChoice {
  seminaryId: number
  seminaryName: string
  /** 1 Minor Seminary, 2 Major Seminary, 3 Religious Seminary. */
  seminaryType: number
  city: string
  stateName: string
  ownerName: string
  portalRole: number
  staffId: number | null
  seminarianId: number | null
}

/** The signed-in person as the Seminary API sends it (`SessionUserResult`); the seminary is 0 until one is chosen. */
export interface SeminarySessionUser {
  userId: number
  firstName: string
  lastName: string
  email: string
  seminaryId: number
  seminaryName: string
  portalRole: number
  staffId: number
  seminarianId: number
  roleNames: string[]
  permissionGroups: string[]
  hasConfidentialDocuments: boolean
}

/** The answer of Sign In and Choose Seminary (`SignInResult`). */
export interface SignInAnswer {
  token: string
  expiresAt: string
  user: SeminarySessionUser
  menu: MenuEntry[]
  seminaries: SeminaryChoice[]
  /** True when the person must pick a seminary before entering (linked to two or more). */
  needsChoice: boolean
}
