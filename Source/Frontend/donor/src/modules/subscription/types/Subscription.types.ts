/** An organisation card of the Subscribe page (`Subscription/GetList`). */
export interface SubscriptionOrganization {
  organizationId: number
  organizationName: string
  hasLogo: boolean
  isSubscribed: boolean
  /** "Paid": the donor's counted organisation donations to the organisation (paid online, cash, approved checks, gift estimates). */
  paidAmount: number
  /** The card shows Donate: the organisation has DMS access and can take online payments. */
  canDonate: boolean
}

/** A group card of the Subscribe page (`Subscription/GetList`): a group the donor joined. */
export interface SubscriptionGroup {
  groupId: number
  groupName: string
  isFamilyGroup: boolean
  purpose: string
  isSubscribed: boolean
}

/** The answer of `Subscription/GetList`. */
export interface SubscriptionList {
  organizations: SubscriptionOrganization[]
  groups: SubscriptionGroup[]
}

/** The answer of `Subscription/GetOrganizationHistory` and `GetGroupHistory`. */
export interface SubscriptionHistory {
  /** "Last, First", "EDV Super Admin" or "-". */
  referredBy: string
  referredOn: string | null
  joinedOn: string | null
}

/** The body of `Subscription/SetOrganization` (the new value). */
export interface OrganizationSubscriptionInput {
  organizationId: number
  isSubscribed: boolean
}

/** The body of `Subscription/SetGroup` (the new value). */
export interface GroupSubscriptionInput {
  groupId: number
  isSubscribed: boolean
}

/** What a history dialog or a confirmation is about: an organisation or a group, with its id and name. */
export interface SubscriptionTarget {
  kind: 'organization' | 'group'
  id: number
  name: string
  isSubscribed: boolean
}
