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
export type PrayerVisibility = 'wall' | 'clergy'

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
  /** The files attached to the message. */
  attachments: ConversationAttachmentRow[]
}

/** One file attached to a message; downloaded with `CommunicationCenter/GetConversationAttachment`. */
export interface ConversationAttachmentRow {
  id: number
  messageId: number
  originalFileName: string
  contentType: string
  fileSize: number
}

/** The body of `CommunicationCenter/StartConversation`. */
export interface ConversationStartInput {
  subject: string
  body: string
  /** The pastor or associate pastor, or null for the parish office. */
  recipientUserId: number | null
}

/** A user of the parish a new message can go to: a priest, admin or staff user (`GetMessageRecipients`). */
export interface MessageRecipientRow {
  userId: number
  name: string
  /** Pastor, Associate Pastor or Assistant Pastor. */
  roleName: string
}

/** A person to write to, chosen on another page (the Community Directory); the API decides whether the person may receive it. */
export interface MessageRecipientPreset {
  /** The person's sign-in account, or null for the parish office (an association whose head does not sign in). */
  userId: number | null
  name: string
  /** A subject to start with ("About Music Ministry"), or none. */
  subject?: string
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

/** The kind of a pastor post (`Parish.PastorPost.PostType`): 1 a letter of the pastor, 2 a parish bulletin. */
export type PastorPostType = 1 | 2

/** One pastor letter or parish bulletin (`CommunicationCenter/GetPastorPosts`). */
export interface PastorPostRow {
  id: number
  postType: PastorPostType
  title: string
  summary: string | null
  /** Plain text; paragraphs are split by blank lines. */
  body: string
  /** ISO date and time (UTC). */
  publishedAt: string
  authorName: string
}

/** The query of the pastor post list. */
export type PastorPostQuery = Pick<PageQuery, 'pageNumber' | 'pageSize'> & { postType: PastorPostType }

/** The tile of the Pastor And Bulletin tab (`CommunicationCenter/GetPastorPostSummary`). */
export interface PastorPostSummary {
  /** Letters and bulletins published in the last 7 days. */
  newCount: number
  /** True for parish office staff, who may publish and remove posts. */
  canPublish: boolean
}

/** The body of `CommunicationCenter/SavePastorPost`. */
export interface PastorPostInput {
  postType: PastorPostType
  title: string
  summary: string | null
  body: string
}

/** The Publish form of the Pastor And Bulletin tab. */
export interface PastorPostFormValues {
  /** '1' a letter, '2' a bulletin (text for the select). */
  postType: '1' | '2'
  title: string
  summary: string
  body: string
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
