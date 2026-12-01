import type { MembershipStatus } from '../types/Membership.types'

/** The lists the API accepts as `status` of `Membership/GetList` (`MembershipLimits`); the API validator is authoritative. */
export const MEMBERSHIP_STATUSES: readonly MembershipStatus[] = Object.freeze(['Referred', 'Invited'] as const)

/** True when the text is a list the API accepts. */
export const isMembershipStatus = (value: string): value is MembershipStatus => MEMBERSHIP_STATUSES.some((status) => status === value)
