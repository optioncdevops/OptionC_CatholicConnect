import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The tabs of the Communication Center. */
export type CommunicationTab = 'messages' | 'notifications' | 'alerts' | 'pastor' | 'prayer' | 'newsletters'

/** The paging the Communication Center lists send (newest first; the API whitelists no sort). */
export type CommunicationQuery = Pick<PageQuery, 'pageNumber' | 'pageSize'> & { search?: string }

/** The switches of one news category (`CommunicationCenter/GetCommunicationPreferences`). */
export interface NewsCategoryAlert {
  categoryId: number
  name: string
  sms: boolean
  email: boolean
  notification: boolean
}

/** The alert preferences of the signed-in user: the channel switches, the quiet hours (`HH:mm` or null) and the news categories of the diocese. */
export interface CommunicationPreferences {
  smsOn: boolean
  emailOn: boolean
  notificationOn: boolean
  quietFrom: string | null
  quietUntil: string | null
  categories: NewsCategoryAlert[]
  /** Read only: the parish holds Arc Alerts in CFR, so the SMS and Email switches are also applied to the user's Arc Alerts text and email alerts on save. */
  readonly arcAlertsEnabled?: boolean
}

/** One prayer request (`GetPrayerWall`, `GetMyPrayerRequests`, `GetClergyPrayerRequests`). */
export interface PrayerRequestRow {
  id: number
  prayFor: string | null
  category: string
  intention: string
  /** 1 all, 2 prayer wall, 3 prayer chain, 4 clergy only. */
  visibility: number
  /** ISO date-time of the last valid day. */
  validUntil: string
  includeAtMass: boolean
  priestContact: boolean
  createdAt: string
  requestedBy: string
  prayedCount: number
  prayedByMe: boolean
}

/** Who may see a prayer request (the form value; the API takes its number, 1 to 4). */
export type PrayerVisibility = 'all' | 'wall' | 'chain' | 'clergy'

/** The body of `CommunicationCenter/SavePrayerRequest`. */
export interface PrayerRequestInput {
  prayFor: string | null
  category: string
  intention: string
  visibility: number
  /** ISO date (`yyyy-MM-dd`). */
  validUntil: string
  includeAtMass: boolean
  priestContact: boolean
}

/** One conversation with the parish office (`CommunicationCenter/GetConversations`). */
export interface ConversationRow {
  id: number
  subject: string
  lastMessageAt: string
  memberName: string
  /** The priest it was sent to, or null when it went to the parish office. */
  recipientName: string | null
  /** True when the signed-in user is the member of the conversation (false for the parish office). */
  isMine: boolean
  lastMessage: string | null
  unreadCount: number
}

/** One message of a conversation (`CommunicationCenter/GetConversationMessages`). */
export interface ConversationMessageRow {
  id: number
  body: string
  createdAt: string
  readAt: string | null
  fromName: string
  /** True when the signed-in user wrote it. */
  isMine: boolean
}

/** The body of `CommunicationCenter/StartConversation`. */
export interface ConversationStartInput {
  subject: string
  body: string
  /** The pastor or associate pastor, or null for the parish office. */
  recipientUserId: number | null
}

/** A priest of the parish a new message can go to (`GetMessageRecipients`). */
export interface MessageRecipientRow {
  userId: number
  name: string
  /** Pastor, Associate Pastor or Assistant Pastor. */
  roleName: string
}

/** A person to write to, chosen on another page (the Community Directory); the API decides whether the person may receive it. */
export interface MessageRecipientPreset {
  userId: number
  name: string
}

/** The route state of `/communication-center`: `messageTo` opens New Message addressed to that person. */
export interface CommunicationCenterRouteState {
  messageTo?: MessageRecipientPreset
}

/** The body of `CommunicationCenter/ReplyConversation`. */
export interface ConversationReplyInput {
  id: number
  body: string
}

/** One newsletter publication with the subscription of the signed-in user (`CommunicationCenter/GetNewsletterSubscriptions`). */
export interface NewsletterSubscriptionRow {
  publicationId: number
  name: string
  isSubscribed: boolean
}

/** The body of `CommunicationCenter/SaveNewsletterSubscription`. */
export interface NewsletterSubscriptionInput {
  publicationId: number
  isSubscribed: boolean
}

/** One notification of the signed-in user (`Notification/GetNotifications`). */
export interface CenterNotificationRow {
  id: number
  title: string
  content: string | null
  linkPath: string | null
  createdAt: string
  readAt: string | null
  fromName: string | null
}

/** The query of the notification list. */
export type CenterNotificationQuery = Pick<PageQuery, 'pageNumber' | 'pageSize'> & { unreadOnly: boolean }

/** The unread count of the bell (`Notification/GetNotificationSummary`; the newest rows are not used here). */
export interface CenterNotificationSummary {
  unreadCount: number
}

/** A letter of the pastor (sample content: the Parish API has no pastor letters yet). */
export interface PastorLetter {
  id: string
  title: string
  summary: string
  /** ISO date. */
  sentOn: string
  paragraphs: string[]
}

/** An issue of the weekly bulletin (sample content: the Parish API has no bulletin yet). */
export interface BulletinIssue {
  id: string
  title: string
  /** ISO date. */
  publishedOn: string
  inside: string[]
}

/** The New Message form (a message to the parish office). */
export interface NewMessageFormValues {
  /** Who receives it: 'office' for the parish office, or the user id (as text) of the pastor or an associate pastor. */
  to: string
  subject: string
  message: string
}

/** The Submit A Prayer Request form. */
export interface PrayerRequestFormValues {
  prayFor: string
  category: string
  intention: string
  visibility: PrayerVisibility
  /** ISO date (`yyyy-MM-dd`). */
  validUntil: string
  includeAtMass: boolean
  priestContact: boolean
}

/** The quiet hours of the alert preferences (both blank, or both `HH:mm`). */
export interface QuietHoursFormValues {
  quietFrom: string
  quietUntil: string
}
