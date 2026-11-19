import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/** The share links of an event (`Invitation/GetShareLinks`); they point to the public pages of the participant portal (phase 5). */
export interface ShareLinks {
  eventName: string
  /** True when the event is Completed: the links are shown read only. */
  isCompleted: boolean
  registrationUrl: string
  invitationUrl: string
  facebookUrl: string
  twitterUrl: string
}

/** One recipient of a sent invitation, a row of the history (`Invitation/GetInvitations`). */
export interface Invitation {
  id: number
  invitationId: number
  email: string
  subject: string
  /** 1 Not Sent, 2 Sent. */
  status: number
  /** When the mail was sent (UTC, without a zone suffix); `null` when it was not sent. */
  sentAt: string | null
  /** When the invitation was saved (UTC, without a zone suffix). */
  createdAt: string
}

/** One page of the history with the event header (`isModuleEnabled` is always true: invitations have no module switch). */
export interface InvitationPage extends PagedResult<Invitation> {
  eventName: string
  /** True when the event is Completed: Send is refused (409), the page is read only. */
  isCompleted: boolean
  isModuleEnabled: boolean
  totalPages: number
}

/** The query of the history: the event and the page; newest first unless sorted by `createdAt` ascending or by `email`; search = start of the address. */
export interface InvitationQuery extends PageQuery {
  eventId: number
}

/** The body of `Invitation/SendInvitation`; the event id travels in the query string. */
export interface InvitationInput {
  subject: string
  message: string | null
  recipients: string[]
}

/** The values of the Send Invitation form; the recipients are one text, separated by commas or new lines. */
export interface InvitationFormValues {
  subject: string
  message: string
  recipients: string
}

/** The answer of a send: how many recipients were saved and how many mails went out. */
export interface InvitationSendResult {
  invitationId: number
  recipientCount: number
  sentCount: number
}

/** An event of the picker (`Event/GetEvents`, all tabs): the id, the name, the start date and the phase are read. */
export interface PromotionEventPick {
  id: number
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The query of the event picker: every event (tab 0), searched by the start of the name, sorted by name. */
export interface PromotionEventPickQuery extends PageQuery {
  tab: 0
}
