import type { MenuEntry } from '@app/types/session'

/** A seminary the person may work in (`SeminaryChoiceResult`). */
export interface SeminaryChoice {
  seminaryId: number
  seminaryName: string
  seminaryType: number
  city: string
  stateName: string
  ownerName: string
}

/** The signed-in person as the Seminary API sends it (`SessionUserResult`, the fields the frame uses). */
export interface PortalSessionUser {
  userId: number
  firstName: string
  lastName: string
  email: string
  seminaryId: number
  seminaryName: string
  roleNames: string[]
}

/** The answer of Choose Seminary (`SignInResult`). */
export interface SignInAnswer {
  token: string
  user: PortalSessionUser
  menu: MenuEntry[]
}

/** A menu whose page has no Seminary API yet: its route shows "Not Available Yet" (no made-up data). */
export interface PendingPage {
  path: string
  /** What the page will hold once its API is built. */
  summary: string
}
