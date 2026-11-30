import type { TableState } from '@app/components/dataTable'
import { fromUsDate, todayIsoDate, toUsDate } from '@app/utilities/dateFormat'
import { richTextToPlain } from '@app/utilities/richText'
import { emptyToUndefined, flagToBoolean, idToText, joinFilled, splitList, toArray, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  LegacyNotificationDetail,
  LegacyNotificationForm,
  LegacyNotificationListPage,
  LegacySelectOption,
  NotificationDetail,
  NotificationFormData,
  NotificationFormOptions,
  NotificationFormValues,
  NotificationOption,
  NotificationRecipientKind,
  NotificationSaveInput,
  NotificationSummary,
  ParishNotificationFormValues,
  ParishNotificationInput,
  ParishNotificationOption,
  ParishNotificationQuery,
  ParishNotificationScope,
  ParishNotificationSummary,
} from '../types/Notification.types'
import {
  NOTIFICATION_SCHOOL_USER_GROUPS,
  PARISH_NOTIFICATION_SCOPES,
  PARISH_NOTIFICATION_USER_GROUPS,
  RELIGIOUS_ED_SCHOOLS_VALUE,
  isNotificationRecipientKind,
  isParishNotificationScope,
} from '../validators/Notification.validator'

/** The page title and toast title of the Notification pages. */
export const NOTIFICATION_TITLE = 'Notifications'

/** The routes of the Notification pages (rule F-22): the list (also the menu route of feature 51), and the add and edit form (the id in `location.state`). */
export const NOTIFICATION_PATHS = Object.freeze({ list: '/notifications', add: '/add-notification', edit: '/edit-notification' } as const)

/** The id the edit page received in `location.state` (`{ id }`); undefined when missing or not a positive whole number. */
export const notificationIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The tab the list page opens on, or the recipient type the add page starts with (`{ tab }` in `location.state`); Schools by default. */
export const notificationTabFromState = (state: unknown): NotificationRecipientKind => {
  if (typeof state !== 'object' || state === null || !('tab' in state)) return 'schools'
  return isNotificationRecipientKind(state.tab) ? state.tab : 'schools'
}

/** The list from the legacy answer, in its order (latest start first). The display lists lose the leading space and `&amp;` entities of the legacy text. */
export const toNotificationSummaries = (data: LegacyNotificationListPage | null | undefined): NotificationSummary[] =>
  toArray(data?.Notifications?.Notification).map((row) => ({
    id: toPositiveInt(row.ID) ?? 0,
    subject: row.Subject ?? '',
    startDate: fromUsDate(row.StartDate),
    endDate: fromUsDate(row.EndDate),
    isCancelled: flagToBoolean(row.IsCancelled),
    sendToDiocese: flagToBoolean(row.SendToDiocese),
    schools: richTextToPlain(row.SchoolList),
    schoolUsers: richTextToPlain(row.SchoolUserList),
  }))

/** A legacy option as a picker option (a school without a city has no `Display`: its value is shown). */
const toOption = (option: LegacySelectOption): NotificationOption => ({ value: option.Value, label: richTextToPlain(option.Display) || option.Value })

/** The form's options from the legacy answer: the schools without the Religious Ed option, the user groups limited to Administrators and Staff (their labels when the answer has none). */
const toFormOptions = (data: LegacyNotificationForm | null | undefined): NotificationFormOptions => {
  const groups = toArray(data?.SchoolUsersGroups?.SelectOption).map(toOption).filter((group) => NOTIFICATION_SCHOOL_USER_GROUPS.some((allowed) => allowed.value === group.value))
  return {
    schools: toArray(data?.Schools?.SelectOption).filter((option) => option.Value !== RELIGIOUS_ED_SCHOOLS_VALUE).map(toOption),
    schoolUserGroups: groups.length > 0 ? groups : NOTIFICATION_SCHOOL_USER_GROUPS.map((group) => ({ ...group })),
  }
}

/** The notification of the legacy detail answer. */
const toNotificationDetail = (row: LegacyNotificationDetail): NotificationDetail => ({
  id: toPositiveInt(row.ID) ?? 0,
  subject: row.Subject ?? '',
  content: row.Content ?? '',
  startDate: fromUsDate(row.StartDate),
  endDate: fromUsDate(row.EndDate),
  isCancelled: flagToBoolean(row.IsCancelled),
  sendToDiocese: flagToBoolean(row.SendToDiocese),
  schoolIds: splitList(row.SchoolList).filter((value) => value !== RELIGIOUS_ED_SCHOOLS_VALUE),
  schoolUserIds: splitList(row.SchoolUserList).filter((value) => NOTIFICATION_SCHOOL_USER_GROUPS.some((group) => group.value === value)),
})

/** The form page's data from the legacy `GetForm` answer. */
export const toNotificationFormData = (data: LegacyNotificationForm | null | undefined): NotificationFormData => ({
  options: toFormOptions(data),
  notification: data?.Notification ? toNotificationDetail(data.Notification) : undefined,
})

/** A new school notification form: today to today, no school and no user group chosen. */
export const emptyNotification = (): NotificationFormValues => {
  const today = todayIsoDate()
  return { subject: '', content: '', startDate: today, endDate: today, recipientIds: [], audienceIds: [], sendToDioceseUsers: false }
}

/** Fills the edit form from the notification (the legacy notification always addresses schools). */
export const toNotificationFormValues = (notification: NotificationDetail): NotificationFormValues => ({
  subject: notification.subject,
  content: notification.content,
  startDate: notification.startDate,
  endDate: notification.endDate,
  recipientIds: notification.schoolIds,
  audienceIds: notification.schoolUserIds,
  sendToDioceseUsers: notification.sendToDiocese,
})

/** The body of the legacy save: the subject trimmed, the dates as `MM/dd/yyyy`, the schools and school user groups joined; `notificationId` 0 for a new notification. */
export const toNotificationSaveInput = (values: NotificationFormValues, id: number | undefined): NotificationSaveInput => ({
  notificationId: id ?? 0,
  subject: values.subject.trim(),
  content: values.content.trim(),
  startDate: toUsDate(values.startDate),
  endDate: toUsDate(values.endDate),
  sendToDioceseUsers: values.sendToDioceseUsers,
  schoolList: values.recipientIds.join(','),
  schoolUsersList: values.audienceIds.join(','),
})

/** The query of the parish notification list from the table state: `sortBy` is the column id (`title` or `createdAt`, the ones the API sorts by). */
export const toParishNotificationQuery = (state: TableState): ParishNotificationQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** Who a parish notification went to: Every Parish, the vicariate name, or the number of chosen parishes. */
export const parishScopeText = (notification: Pick<ParishNotificationSummary, 'scope' | 'vicariateName' | 'parishCount'>): string => {
  switch (notification.scope) {
    case PARISH_NOTIFICATION_SCOPES.everyParish:
      return 'Every Parish'
    case PARISH_NOTIFICATION_SCOPES.vicariate:
      return notification.vicariateName ?? 'One Vicariate'
    case PARISH_NOTIFICATION_SCOPES.chosenParishes:
      return notification.parishCount === 1 ? '1 Parish' : `${String(notification.parishCount)} Parishes`
  }
}

/** The parish user groups a notification addressed (Administrators, Staff or both). */
export const parishAudienceText = (notification: Pick<ParishNotificationSummary, 'toAdministrators' | 'toStaff'>): string =>
  joinFilled(PARISH_NOTIFICATION_USER_GROUPS.map((group) => ((group.value === 'administrators' ? notification.toAdministrators : notification.toStaff) ? group.label : undefined)))

/** The names of the parishes of a notification, comma-joined. */
export const parishNamesText = (parishes: readonly ParishNotificationOption[] | undefined): string => joinFilled((parishes ?? []).map((parish) => parish.name))

/** Vicariates or parishes as picker options (the id as text). */
export const toParishNotificationPickerOptions = (items: readonly ParishNotificationOption[] | undefined): NotificationOption[] =>
  (items ?? []).map((item) => ({ value: idToText(item.id), label: item.name }))

/** A new parish notification form: today to today, to every parish, no user group chosen. */
export const emptyParishNotification = (): ParishNotificationFormValues => ({
  title: '',
  content: '',
  startDate: todayIsoDate(),
  endDate: todayIsoDate(),
  audienceIds: [],
  scope: String(PARISH_NOTIFICATION_SCOPES.everyParish),
  vicariateId: '',
  parishIds: [],
})

/** The scope of the form value (the validator has checked it is one of the options; Every Parish otherwise). */
const toScope = (value: string): ParishNotificationScope => {
  if (isParishNotificationScope(value, PARISH_NOTIFICATION_SCOPES.vicariate)) return PARISH_NOTIFICATION_SCOPES.vicariate
  if (isParishNotificationScope(value, PARISH_NOTIFICATION_SCOPES.chosenParishes)) return PARISH_NOTIFICATION_SCOPES.chosenParishes
  return PARISH_NOTIFICATION_SCOPES.everyParish
}

/** The body of `SaveParishNotification`: the texts trimmed, the dates as `yyyy-MM-dd`, the user groups as flags, the vicariate only for scope 2 and the parishes only for scope 3. */
export const toParishNotificationInput = (values: ParishNotificationFormValues): ParishNotificationInput => ({
  title: values.title.trim(),
  content: values.content.trim(),
  startDate: values.startDate,
  endDate: values.endDate,
  toAdministrators: values.audienceIds.includes('administrators'),
  toStaff: values.audienceIds.includes('staff'),
  scope: toScope(values.scope),
  vicariateId: isParishNotificationScope(values.scope, PARISH_NOTIFICATION_SCOPES.vicariate) ? toPositiveInt(values.vicariateId) : undefined,
  parishIds: isParishNotificationScope(values.scope, PARISH_NOTIFICATION_SCOPES.chosenParishes)
    ? values.parishIds.map((id) => toPositiveInt(id)).filter((id): id is number => id !== undefined)
    : [],
})
