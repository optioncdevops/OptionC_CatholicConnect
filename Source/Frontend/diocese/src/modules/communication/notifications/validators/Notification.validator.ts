import { z } from 'zod'
import { hasRichText } from '@app/utilities/hasRichText'
import { richTextLength, hasMarkup } from '@app/utilities/richText'
import { todayIsoDate } from '@app/utilities/dateFormat'
import type { NotificationRecipientKind } from '../types/Notification.types'

/*
 * Form rules of the Notification pages: a preview only. The legacy API checks nothing itself (Inventory F, section 3), so these rules are the
 * only ones before the procedure; the limits mirror the legacy columns.
 */

/** Column sizes of the legacy dbo.Notifications (Title varchar(100); Content varchar(max)) and the text limit of every rich-text field (1,000 characters, owner request 2026-12-17). */
export const NOTIFICATION_FIELD_LIMITS = Object.freeze({ subject: 100, contentText: 1000 } as const)

/** The school user groups a notification may address (legacy permission ids): 9 Administrators, 4 Staff. Parents and students are not offered. */
export const NOTIFICATION_SCHOOL_USER_GROUPS: readonly { value: string; label: string }[] = Object.freeze([
  { value: '9', label: 'Administrators' },
  { value: '4', label: 'Staff' },
])

/** The legacy school option of the Religious Ed schools, which the owner dropped: never offered nor sent. */
export const RELIGIOUS_ED_SCHOOLS_VALUE = '-2'

/**
 * The recipient kinds with their labels: the tabs of the list page (`tabId`) and the Recipient Type choice of the add page (owner decision O4:
 * one Notification page, two target types). Schools go through the legacy school system, Parishes through the Diocese API.
 */
export const NOTIFICATION_RECIPIENT_KINDS: readonly { key: NotificationRecipientKind; tabId: string; label: string }[] = Object.freeze([
  { key: 'schools', tabId: 'tabSchoolNotifications', label: 'Schools' },
  { key: 'parishes', tabId: 'tabParishNotifications', label: 'Parishes' },
])

/** The texts of the form rules: Title Case sentences that name the field. */
export const NOTIFICATION_MESSAGES = Object.freeze({
  subjectRequired: 'Subject Is Required.',
  subjectTooLong: 'Subject Cannot Exceed 100 Characters.',
  contentRequired: 'Content Is Required.',
  contentTooLong: 'Content Cannot Exceed 1,000 Characters.',
  startDateRequired: 'Start Date Is Required.',
  endDateRequired: 'End Date Is Required.',
  endBeforeStart: 'End Date Cannot Be Before Start Date.',
  schoolsRequired: 'Schools Are Required.',
  schoolUsersRequired: 'School Users Are Required.',
  schoolUsersNotAllowed: 'School Users Can Only Be Administrators Or Staff.',
} as const)

/** Whether a value is one of the recipient kinds. */
export const isNotificationRecipientKind = (value: unknown): value is NotificationRecipientKind => NOTIFICATION_RECIPIENT_KINDS.some((item) => item.key === value)

/** The schema of the school notification form: subject (100), content, both dates (end not before start), at least one school and at least one allowed user group. */
export const notificationSchema = z
  .object({
    subject: z.string().trim().min(1, NOTIFICATION_MESSAGES.subjectRequired).max(NOTIFICATION_FIELD_LIMITS.subject, NOTIFICATION_MESSAGES.subjectTooLong),
    content: z.string().trim().min(1, NOTIFICATION_MESSAGES.contentRequired).refine(hasRichText, NOTIFICATION_MESSAGES.contentRequired).refine((html) => richTextLength(html) <= NOTIFICATION_FIELD_LIMITS.contentText, NOTIFICATION_MESSAGES.contentTooLong),
    startDate: z.string().min(1, NOTIFICATION_MESSAGES.startDateRequired),
    endDate: z.string().min(1, NOTIFICATION_MESSAGES.endDateRequired),
    recipientIds: z.array(z.string()),
    audienceIds: z.array(z.string()),
    sendToDioceseUsers: z.boolean(),
  })
  .superRefine((values, context) => {
    if (values.startDate !== '' && values.endDate !== '' && values.endDate < values.startDate) {
      context.addIssue({ code: 'custom', message: NOTIFICATION_MESSAGES.endBeforeStart, path: ['endDate'] })
    }
    if (values.recipientIds.length === 0) context.addIssue({ code: 'custom', message: NOTIFICATION_MESSAGES.schoolsRequired, path: ['recipientIds'] })
    if (values.audienceIds.length === 0) context.addIssue({ code: 'custom', message: NOTIFICATION_MESSAGES.schoolUsersRequired, path: ['audienceIds'] })
    else if (values.audienceIds.some((id) => !NOTIFICATION_SCHOOL_USER_GROUPS.some((group) => group.value === id))) {
      context.addIssue({ code: 'custom', message: NOTIFICATION_MESSAGES.schoolUsersNotAllowed, path: ['audienceIds'] })
    }
  })

/*
 * Form rules of the parish notifications: a preview of the Diocese API's `ParishNotificationValidator`, which is authoritative. The limits
 * mirror `ParishNotificationLimits` (Diocese.ParishNotification: Title 100, Content 2000; at most 500 chosen parishes).
 */

/** Text limits of a parish notification (`ParishNotificationLimits`; the API validator is authoritative). */
export const PARISH_NOTIFICATION_FIELD_LIMITS = Object.freeze({ title: 100, content: 2000 } as const)

/** The most parishes a Chosen Parishes notification may name (`ParishNotificationLimits.MaxParishes`). */
export const PARISH_NOTIFICATION_MAX_PARISHES = 500

/** The scopes of a parish notification (`ParishNotificationScope`). */
export const PARISH_NOTIFICATION_SCOPES = Object.freeze({ everyParish: 1, vicariate: 2, chosenParishes: 3 } as const)

/** The Send To choices of the parish form: the scope as text with its label. */
export const PARISH_NOTIFICATION_SCOPE_OPTIONS: readonly { value: string; label: string }[] = Object.freeze([
  { value: '1', label: 'Every Parish' },
  { value: '2', label: 'One Deanery' },
  { value: '3', label: 'Chosen Parishes' },
])

/** The parish user groups a parish notification may address (`toAdministrators`, `toStaff`). */
export const PARISH_NOTIFICATION_USER_GROUPS: readonly { value: string; label: string }[] = Object.freeze([
  { value: 'administrators', label: 'Administrators' },
  { value: 'staff', label: 'Staff' },
])

/** The texts of the parish form rules: Title Case sentences that name the field (the server's text where it has one). */
export const PARISH_NOTIFICATION_MESSAGES = Object.freeze({
  titleHasMarkup: 'Title Cannot Contain HTML Tags.',
  titleRequired: 'Title Is Required.',
  titleTooLong: 'Title Cannot Exceed 100 Characters.',
  contentRequired: 'Content Is Required.',
  contentTooLong: 'Content Cannot Exceed 2000 Characters.',
  startDateRequired: 'Start Date Is Required.',
  endDateRequired: 'End Date Is Required.',
  endBeforeStart: 'End Date Cannot Be Before Start Date.',
  endDateInPast: 'End Date Cannot Be In The Past.',
  usersRequired: 'Choose Parish Administrators, Staff Or Both.',
  scopeRequired: 'Send To Is Required.',
  vicariateRequired: 'Deanery Is Required.',
  parishesRequired: 'At Least One Parish Is Required.',
  parishesTooMany: 'Parishes Cannot Exceed 500.',
} as const)

/** Whether a scope text (a form value) is the given scope. */
export const isParishNotificationScope = (value: string, scope: number): boolean => value === String(scope)

/**
 * The schema of the parish notification form: title (100), content (2000), both dates (end not before start), at least one user group, the
 * scope, the vicariate for scope 2, 1 to 500 parishes for scope 3.
 */
export const parishNotificationSchema = z
  .object({
    title: z.string().trim().min(1, PARISH_NOTIFICATION_MESSAGES.titleRequired).max(PARISH_NOTIFICATION_FIELD_LIMITS.title, PARISH_NOTIFICATION_MESSAGES.titleTooLong).refine((value) => !hasMarkup(value), PARISH_NOTIFICATION_MESSAGES.titleHasMarkup),
    content: z.string().trim().min(1, PARISH_NOTIFICATION_MESSAGES.contentRequired).max(PARISH_NOTIFICATION_FIELD_LIMITS.content, PARISH_NOTIFICATION_MESSAGES.contentTooLong),
    startDate: z.string().min(1, PARISH_NOTIFICATION_MESSAGES.startDateRequired),
    endDate: z.string().min(1, PARISH_NOTIFICATION_MESSAGES.endDateRequired),
    audienceIds: z.array(z.string()),
    scope: z.string().refine((value) => PARISH_NOTIFICATION_SCOPE_OPTIONS.some((option) => option.value === value), PARISH_NOTIFICATION_MESSAGES.scopeRequired),
    vicariateId: z.string().nullable(),
    parishIds: z.array(z.string()),
  })
  .superRefine((values, context) => {
    if (values.startDate !== '' && values.endDate !== '' && values.endDate < values.startDate) {
      context.addIssue({ code: 'custom', message: PARISH_NOTIFICATION_MESSAGES.endBeforeStart, path: ['endDate'] })
    }
    // The form only adds (a sent notification cannot be edited), so an End Date before today is always refused, as on the server.
    if (values.endDate !== '' && values.endDate < todayIsoDate()) {
      context.addIssue({ code: 'custom', message: PARISH_NOTIFICATION_MESSAGES.endDateInPast, path: ['endDate'] })
    }
    if (!values.audienceIds.some((id) => PARISH_NOTIFICATION_USER_GROUPS.some((group) => group.value === id))) {
      context.addIssue({ code: 'custom', message: PARISH_NOTIFICATION_MESSAGES.usersRequired, path: ['audienceIds'] })
    }
    if (isParishNotificationScope(values.scope, PARISH_NOTIFICATION_SCOPES.vicariate) && !values.vicariateId) {
      context.addIssue({ code: 'custom', message: PARISH_NOTIFICATION_MESSAGES.vicariateRequired, path: ['vicariateId'] })
    }
    if (isParishNotificationScope(values.scope, PARISH_NOTIFICATION_SCOPES.chosenParishes)) {
      if (values.parishIds.length === 0) context.addIssue({ code: 'custom', message: PARISH_NOTIFICATION_MESSAGES.parishesRequired, path: ['parishIds'] })
      else if (values.parishIds.length > PARISH_NOTIFICATION_MAX_PARISHES) context.addIssue({ code: 'custom', message: PARISH_NOTIFICATION_MESSAGES.parishesTooMany, path: ['parishIds'] })
    }
  })
