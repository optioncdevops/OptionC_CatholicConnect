import type { PageQuery } from '@app/api/unwrapEnvelope'

/**
 * Types of the Notification pages (owner decision O4: one page, two recipient types). The school notifications come from the legacy OptionC
 * Diocese API (`Notifications` controller) through the Diocese API's forwarder (`/diocese/api/v1/Legacy/...`); the parish notifications come
 * from the Diocese API itself (`ParishNotification` controller, the `ParishNotification*` types at the end). Inside `resultData` the legacy API sends the XML of its procedures turned into JSON
 * (Doc/Migration/OptionCDioceseApi/Inventory/F_notifications_datarequests.md, sections 1 to 4): PascalCase names, every value as text, a
 * missing value left out, a one-item list as the item itself, `null` when there is nothing. The `Legacy*` types describe that answer; the
 * other types are what the pages show (built in `utils/notificationUtils.ts`).
 */

/** One option of a legacy select list (`Schools.SelectOption`, `SchoolUsersGroups.SelectOption`). `Display` is absent for a school without a city. */
export interface LegacySelectOption {
  Value: string
  Display?: string
  IsSelected?: string
}

/** One row of the legacy `Notifications/GetList` answer. `SchoolList` and `SchoolUserList` are display names joined by ", ", with a leading space and `&amp;` entities. */
export interface LegacyNotificationRow {
  ID: string
  Subject?: string
  IsCancelled?: string
  StartDate?: string
  EndDate?: string
  SendToDiocese?: string
  SchoolList?: string
  SchoolUserList?: string
}

/** The legacy `Notifications/GetList` answer (`null` when the user has no notification in the window). */
export interface LegacyNotificationListPage {
  Notifications?: { Notification?: LegacyNotificationRow | LegacyNotificationRow[] }
}

/** The notification of the legacy `Notifications/GetForm` detail answer. `SchoolList` holds the option values (`-1,G5,8601`), `SchoolUserList` the permission ids (`4,9`). */
export interface LegacyNotificationDetail {
  ID: string
  Subject?: string
  Content?: string
  IsDeleted?: string
  IsCancelled?: string
  StartDate?: string
  EndDate?: string
  SendToDiocese?: string
  SchoolList?: string
  SchoolUserList?: string
}

/** The legacy `Notifications/GetForm` answer: the school options and user groups, plus the notification when an id was asked for (absent when it is not one of the diocese's). */
export interface LegacyNotificationForm {
  Schools?: { SelectOption?: LegacySelectOption | LegacySelectOption[] }
  SchoolUsersGroups?: { SelectOption?: LegacySelectOption | LegacySelectOption[] }
  Notification?: LegacyNotificationDetail
}

/** The body of the legacy `Notifications/SaveNotification` (`notificationId` 0 adds, above 0 updates). The forwarder adds the diocese and the legacy user. */
export interface NotificationSaveInput {
  notificationId: number
  subject: string
  content: string
  /** `MM/dd/yyyy`, as the legacy procedure reads it. */
  startDate: string
  endDate: string
  sendToDioceseUsers: boolean
  /** Comma-joined school option values: `-1` all Catholic schools, `G{id}` a school group, a school id. */
  schoolList: string
  /** Comma-joined permission ids of the school users (9 Administrators, 4 Staff). */
  schoolUsersList: string
}

/** A notification as the list shows it. */
export interface NotificationSummary {
  id: number
  subject: string
  /** `yyyy-MM-dd`. */
  startDate: string
  endDate: string
  isCancelled: boolean
  sendToDiocese: boolean
  schools: string
  schoolUsers: string
}

/**
 * Who a notification goes to: the Catholic schools (legacy school system; the owner dropped Religious Ed) or the parishes (Diocese API). It is
 * also the key of the list page's tabs and of the add page's Recipient Type choice (`NOTIFICATION_RECIPIENT_KINDS`, validator).
 */
export type NotificationRecipientKind = 'schools' | 'parishes'

/** One option of a recipient or audience picker. */
export interface NotificationOption {
  value: string
  label: string
}

/** The options of the notification form, from the legacy `GetForm` answer. */
export interface NotificationFormOptions {
  /** The schools options: All Catholic Schools (`-1`), the school groups (`G{id}`) and the schools. */
  schools: NotificationOption[]
  /** The school user groups the legacy answer offers (filtered to the allowed ones in the utils). */
  schoolUserGroups: NotificationOption[]
}

/** The notification of the edit form, from the legacy `GetForm` detail answer. */
export interface NotificationDetail {
  id: number
  subject: string
  content: string
  /** `yyyy-MM-dd`. */
  startDate: string
  endDate: string
  isCancelled: boolean
  sendToDiocese: boolean
  schoolIds: string[]
  schoolUserIds: string[]
}

/** The notification form page's data: the options and, for an edit, the notification (undefined when it is not one of the diocese's). */
export interface NotificationFormData {
  options: NotificationFormOptions
  notification: NotificationDetail | undefined
}

/** The values of the school notification form. */
export interface NotificationFormValues {
  subject: string
  content: string
  /** `yyyy-MM-dd` (date input). */
  startDate: string
  endDate: string
  /** The chosen schools: `-1` all Catholic schools, `G{id}` a school group or a school id. */
  recipientIds: string[]
  /** The school user groups addressed: `9` Administrators, `4` Staff. */
  audienceIds: string[]
  /** Not shown (the diocese-users target served the legacy portal's header): kept from an edited notification so a save does not drop it. */
  sendToDioceseUsers: boolean
}

/** Who a parish notification goes to (the API's `ParishNotificationScope`): 1 every parish of the diocese, 2 the parishes of one vicariate, 3 the chosen parishes. */
export type ParishNotificationScope = 1 | 2 | 3

/** The query of the parish notification list: `search` matches the title, `sortBy` is `createdAt` (the default, newest first) or `title`. */
export type ParishNotificationQuery = PageQuery

/** One parish notification of the list (`GetParishNotifications`). */
export interface ParishNotificationSummary {
  id: number
  title: string
  scope: ParishNotificationScope
  /** The vicariate of a scope 2 notification. */
  vicariateName?: string | null
  /** The parishes the notification went to. */
  parishCount: number
  /** The parish users it reached. */
  recipientCount: number
  toAdministrators: boolean
  toStaff: boolean
  /** ISO date-time (UTC). */
  createdAt: string
  createdByName?: string | null
  /** ISO date-time (UTC) of the cancellation; `null` while the notification is active. */
  cancelledAt?: string | null
  /** The first day the notification is meant for (ISO date); `null` for a notification sent before the dates were asked. */
  startDate?: string | null
  /** The last day the notification is meant for (ISO date); `null` for a notification sent before the dates were asked. */
  endDate?: string | null
}

/** A parish or vicariate of a parish notification. */
export interface ParishNotificationOption {
  id: number
  name: string
}

/** One parish notification (`GetParishNotification`): the summary, the text and the parishes it went to. */
export interface ParishNotification extends ParishNotificationSummary {
  /** Plain text. */
  content: string
  parishes: ParishNotificationOption[]
}

/** A parish the form can choose, with its vicariate. */
export interface ParishNotificationParishOption extends ParishNotificationOption {
  vicariateId?: number | null
}

/** The options of the parish notification form (`GetParishNotificationOptions`): the diocese's vicariates and parishes. */
export interface ParishNotificationOptions {
  vicariates: ParishNotificationOption[]
  parishes: ParishNotificationParishOption[]
}

/** The body of `SaveParishNotification`: the notification is sent at once (no draft, no later edit). */
export interface ParishNotificationInput {
  title: string
  content: string
  /** `yyyy-MM-dd`. */
  startDate: string
  /** `yyyy-MM-dd`, not before `startDate`. */
  endDate: string
  toAdministrators: boolean
  toStaff: boolean
  scope: ParishNotificationScope
  /** Scope 2 only. */
  vicariateId?: number
  /** Scope 3 only (empty otherwise). */
  parishIds: number[]
}

/** The values of the parish notification form (the pickers keep text values). */
export interface ParishNotificationFormValues {
  title: string
  content: string
  /** `yyyy-MM-dd` (date input). */
  startDate: string
  endDate: string
  /** The parish user groups addressed: `administrators` and / or `staff`. */
  audienceIds: string[]
  /** `1`, `2` or `3` (`ParishNotificationScope` as text). */
  scope: string
  /** The vicariate id as text (scope 2); `null` once the select is cleared. */
  vicariateId: string | null
  /** The parish ids as text (scope 3). */
  parishIds: string[]
}
