import type { Option } from '@app/components/formControls'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  DonorEventBase, DonorEventCard, DonorEventGroup, EventDetailsRouteState, EventSettingLine, EventSettingRow, ShareByEmailInput, ShareEmailFormValues,
  ShareGroup, ShareGroupFormValues, ShareToGroupsInput, SocialChannel,
} from '../types/DonorEvent.types'
import type { EventSummary } from '../types/Event.types'

/** The donor-side and Admin event screens of phase 4 (the details identity travels in `location.state`, rule F-22). */
export const DONOR_EVENT_PATHS = Object.freeze({
  details: '/event-details',
  upcoming: '/upcoming-events',
  settings: '/event-settings',
  /** Make Donation of phase 3 (`location.state` `{ eventId }`). */
  donation: '/donation',
  /** The share landing page; the link is this path plus the token. */
  share: '/share/',
} as const)

/** The roles of the Donor app (`Donor.Role`): the Admin of an organisation and a Donor. */
export const EVENT_ROLES = Object.freeze({ admin: 2, donor: 3 } as const)

/** The Suspended status (an event that is never shared). */
const SUSPENDED_STATUS_ID = 4

/** The status filter of the donor cards: empty = Planning and Active (the default), or one shown status (Suspended is never listed). */
export const DONOR_STATUS_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Planning' },
  { value: '2', label: 'Active' },
  { value: '3', label: 'Completed' },
])

/** The social channels of a share link. */
export const SOCIAL_CHANNELS = Object.freeze({ facebook: 1, twitter: 2 } as const satisfies Record<string, SocialChannel>)

/** The status filter of the cards as the API's `statusId` (empty = Planning and Active). */
export const statusFilterOf = (text: string): number | undefined => toPositiveInt(text)

/** The Raised percentage of Goal (0 to 100, rounded; 0 when there is no goal or Raised is hidden). */
export const raisedPercent = (event: Pick<DonorEventBase, 'goalAmount' | 'raisedAmount'>): number => {
  if (event.raisedAmount === null || event.goalAmount <= 0) return 0
  return Math.min(100, Math.round((event.raisedAmount / event.goalAmount) * 100))
}

/** The percentage as text ("45%"). */
export const percentLabel = (percent: number): string => `${String(percent)}%`

/** The cards of a page grouped by organisation, in the order the API sent them. */
export const groupByOrganization = (events: readonly DonorEventCard[]): DonorEventGroup[] => {
  const groups: DonorEventGroup[] = []
  for (const event of events) {
    const last = groups.at(-1)
    if (last?.organizationId === event.organizationId) last.events.push(event)
    else groups.push({ organizationId: event.organizationId, organizationName: event.organizationName, events: [event] })
  }
  return groups
}

/** The event the details page was opened for, from `location.state`; `undefined` when the state holds no event. */
export const detailsStateOf = (state: unknown): EventDetailsRouteState | undefined => {
  if (typeof state !== 'object' || state === null || !('eventId' in state)) return undefined
  const { eventId, fromWishlist } = state as EventDetailsRouteState
  return typeof eventId === 'number' && eventId > 0 ? { eventId, fromWishlist: fromWishlist === true } : undefined
}

/** The absolute share link of a token (`{origin}/share/{token}`); it is never logged or stored by the app. */
export const shareLinkOf = (token: string): string => `${window.location.origin}${DONOR_EVENT_PATHS.share}${encodeURIComponent(token)}`

/** The provider page that shares a link: the Facebook sharer or the Twitter intent. */
export const socialShareUrl = (channel: SocialChannel, link: string): string =>
  channel === SOCIAL_CHANNELS.facebook
    ? `https://www.facebook.com/sharer/sharer.php?u=${encodeURIComponent(link)}`
    : `https://twitter.com/intent/tweet?url=${encodeURIComponent(link)}`

/** A new e-mail share form. */
export const emptyShareEmail = (): ShareEmailFormValues => ({ emails: [], content: '' })

/** A new group share form. */
export const emptyShareGroup = (): ShareGroupFormValues => ({ groupIds: [], description: '' })

/** The body of an e-mail share. */
export const toShareEmailInput = (eventId: number, values: ShareEmailFormValues): ShareByEmailInput => ({
  eventId,
  emails: values.emails.map((email) => email.trim()),
  content: values.content.trim(),
})

/** The body of a group share. */
export const toShareGroupsInput = (eventId: number, values: ShareGroupFormValues): ShareToGroupsInput => ({
  eventId,
  groupIds: values.groupIds.map((id) => toPositiveInt(id) ?? 0),
  description: values.description.trim(),
})

/** The groups of the picker as options, family and friends groups named as such. */
export const shareGroupOptions = (groups: readonly ShareGroup[]): Option[] =>
  groups.map((group) => ({ value: idToText(group.groupId), label: `${group.groupName} (${group.isFamilyGroup ? 'Family Group' : 'Friends Group'})` }))

/** A settings row with the page's change applied. */
export const settingOf = (row: EventSettingRow, changes: Readonly<Record<number, EventSettingLine>>): EventSettingLine =>
  changes[row.eventId] ?? { eventId: row.eventId, isShowRaised: row.isShowRaised, isEventSurvey: row.isEventSurvey }

/** The changed rows of the settings page, to save. */
export const changedSettings = (changes: Readonly<Record<number, EventSettingLine>>): EventSettingLine[] => Object.values(changes)

/** Invite Donors is offered on a fund-raising event that is not Suspended (the API checks it again). */
export const canInviteDonors = (row: Pick<EventSummary, 'isFundRaising' | 'statusId'>): boolean => row.isFundRaising && row.statusId !== SUSPENDED_STATUS_ID

/**
 * The wishlist row of an event as the page knows it now: what Interested / Remove answered in this visit (0 = removed), else what the API
 * listed (`wishlistId`; an older answer only has `isInWishlist`, shown as -1: in the wishlist, row not known, so a click adds it again and
 * learns the row from "Already Added To Wishlist.").
 */
export const currentWishlistId = (event: { eventId: number; isInWishlist: boolean; wishlistId?: number }, answered: ReadonlyMap<number, number>): number =>
  answered.get(event.eventId) ?? (event.wishlistId !== undefined && event.wishlistId > 0 ? event.wishlistId : event.isInWishlist ? -1 : 0)
