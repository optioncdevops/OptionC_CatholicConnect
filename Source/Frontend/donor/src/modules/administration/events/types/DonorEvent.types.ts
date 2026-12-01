import type { PageQuery } from '@app/api/unwrapEnvelope'

//#region Donor events (EventDonor)

/** The columns every donor view of an event shows (`EventDonor/GetEvents`, `EventDonor/GetEventDetails`). */
export interface DonorEventBase {
  eventId: number
  eventName: string
  description: string
  organizationId: number
  organizationName: string
  startDate: string
  endDate: string
  /** The shown status: 1 Planning, 2 Active, 3 Completed, 4 Suspended (Admin details only). */
  statusId: number
  goalAmount: number
  /** Raised, or null when the event's Show Raised Amount is off. */
  raisedAmount: number | null
  isRaisedShown: boolean
  /** Facebook, Twitter and e-mail sharing are allowed (group sharing always is). */
  isGlobalShare: boolean
  /** Donate is offered (the organisation can take the payment). */
  canPay: boolean
}

/** One event card (`EventDonor/GetEvents`). */
export interface DonorEventCard extends DonorEventBase {
  /** The event is in the signed-in donor's wishlist (`EventDonor/GetEvents`; false for an Admin). */
  isInWishlist: boolean
  /** That wishlist row (0 when the event is not in it), for Remove. Missing until the API sends it. */
  wishlistId?: number
  firstImageId: number | null
  imageCount: number
}

/** An image of an event, read through `EventDonor/GetImage`. */
export interface DonorEventImage {
  eventImageId: number
  sortOrder: number
}

/** The details of an event (`EventDonor/GetEventDetails`); times `HH:mm:ss` or null. */
export interface DonorEventDetail extends DonorEventBase {
  /** The event is in the signed-in donor's wishlist (`EventDonor/GetEventDetails`; false for an Admin). */
  isInWishlist: boolean
  /** That wishlist row (0 when the event is not in it), for Remove. Missing until the API sends it. */
  wishlistId?: number
  startTime: string | null
  endTime: string | null
  location: string
  isFundRaising: boolean
  donorCount: number
  invitedByName: string | null
  invitedGroupName: string | null
  invitedOn: string | null
  images: DonorEventImage[]
}

/** The query of the event cards: the paged query plus the shown status (empty = Planning and Active). */
export interface DonorEventQuery extends PageQuery {
  statusId?: number
}

/** The cards of one organisation, as the page shows them under the organisation heading. */
export interface DonorEventGroup {
  organizationId: number
  organizationName: string
  events: DonorEventCard[]
}

/** What the details route receives in `location.state` (rule F-22): the event, and whether it was opened from My Wishlist. */
export interface EventDetailsRouteState {
  eventId: number
  fromWishlist?: boolean
}

/** The answer of `Wishlist/Add` (Interested). */
export interface WishlistAdded {
  outcome: number
  wishlistId: number
  eventId: number
}

//#endregion

//#region Upcoming Events and Event Settings (EventSetting, Admin)

/** One row of Upcoming Events (`EventSetting/GetUpcoming`). */
export interface UpcomingEvent {
  eventId: number
  eventName: string
  startDate: string
  endDate: string
  statusId: number
  goalAmount: number
  raisedAmount: number
}

/** One row of Event Settings (`EventSetting/GetSettings`). */
export interface EventSettingRow {
  eventId: number
  eventName: string
  startDate: string
  statusId: number
  isShowRaised: boolean
  isEventSurvey: boolean
}

/** The two switches of one event, as changed on the page and sent by the save. */
export interface EventSettingLine {
  eventId: number
  isShowRaised: boolean
  isEventSurvey: boolean
}

/** The body of `EventSetting/SaveSettings`. */
export interface EventSettingSaveInput {
  settings: EventSettingLine[]
}

/** The answer of `EventSetting/SaveSettings`. */
export interface EventSettingSaved {
  outcome: number
  savedCount: number
}

//#endregion

//#region Sharing (EventShare)

/** The social channels of a share link: 1 Facebook, 2 Twitter. */
export type SocialChannel = 1 | 2

/** The answer of `EventShare/CreateLink`. */
export interface ShareLinkCreated {
  eventId: number
  channel: number
  token: string
}

/** The body of `EventShare/ShareByEmail`. */
export interface ShareByEmailInput {
  eventId: number
  emails: string[]
  content: string
}

/** The answer of `EventShare/ShareByEmail`. */
export interface ShareEmailSaved {
  eventId: number
  linkCount: number
}

/** A group of the group picker. */
export interface ShareGroup {
  groupId: number
  groupName: string
  isFamilyGroup: boolean
}

/** The answer of `EventShare/GetGroups`: the caller's joined groups that do not have the event yet. */
export interface ShareGroupPicker {
  eventId: number
  eventName: string
  groups: ShareGroup[]
}

/** The body of `EventShare/ShareToGroups`. */
export interface ShareToGroupsInput {
  eventId: number
  groupIds: number[]
  description: string
}

/** One group of the answer of `EventShare/ShareToGroups`: `isShared` false = it was already shared there. */
export interface ShareToGroupsRow {
  groupId: number
  groupName: string
  isShared: boolean
}

/** The answer of `EventShare/ShareToGroups`. */
export interface ShareToGroupsResult {
  rows: ShareToGroupsRow[]
}

/** The values of the e-mail share form (Share and Invite Donors). */
export interface ShareEmailFormValues {
  emails: string[]
  content: string
}

/** The values of the group share form (the group ids as the select holds them). */
export interface ShareGroupFormValues {
  groupIds: string[]
  description: string
}

//#endregion
