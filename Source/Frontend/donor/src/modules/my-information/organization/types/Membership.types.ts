import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The two lists of Organization Details: the accepted memberships (Referred) and the open invitations (Invited). */
export type MembershipStatus = 'Referred' | 'Invited'

/** The query of `Membership/GetList`: the paged query plus the list. */
export interface MembershipQuery extends PageQuery {
  status: MembershipStatus
}

/** A row of `Membership/GetList`: an organisation of the signed-in donor; `membershipId` 0 is the home organisation. */
export interface Membership {
  membershipId: number
  organizationId: number
  organizationName: string
  principalName: string
  address: string
  city: string
  country: string
  zipCode: string
  phoneNumber: string
  /** When the donor was referred (Referred) or invited (Invited). */
  date: string | null
  /** "Last, First", "EDV Super Admin" or "-". */
  referredBy: string
}

/** The body of `Membership/Respond`. */
export interface MembershipRespondInput {
  membershipId: number
  accept: boolean
}
