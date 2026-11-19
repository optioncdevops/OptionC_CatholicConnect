import { idToText } from '@app/utilities/valueConvert'
import type { SubscriptionGroup, SubscriptionOrganization, SubscriptionTarget } from '../types/Subscription.types'

/** The path of the Subscribe page (the Donor menu path, seeded by the database) and of Make Donation, which the Donate link opens. */
export const SUBSCRIPTION_PATHS = Object.freeze({ view: '/subscription', donation: '/donation' } as const)

/** "Name (Id)", as the legacy card shows an organisation. */
export const organizationLabel = (row: SubscriptionOrganization): string => `${row.organizationName} (${idToText(row.organizationId)})`

/** The target of an organisation card. */
export const organizationTarget = (row: SubscriptionOrganization): SubscriptionTarget => ({ kind: 'organization', id: row.organizationId, name: organizationLabel(row), isSubscribed: row.isSubscribed })

/** The target of a group card. */
export const groupTarget = (row: SubscriptionGroup): SubscriptionTarget => ({ kind: 'group', id: row.groupId, name: row.groupName, isSubscribed: row.isSubscribed })

/** The Family Groups and Friends Groups sections of the page (legacy). */
export const splitGroups = (groups: readonly SubscriptionGroup[]): { family: SubscriptionGroup[]; friends: SubscriptionGroup[] } => ({
  family: groups.filter((group) => group.isFamilyGroup),
  friends: groups.filter((group) => !group.isFamilyGroup),
})
