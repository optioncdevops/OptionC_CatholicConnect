import { Bell, BookOpenText, CalendarClock, CalendarDays, Church, ClipboardCheck, ClipboardList, HandHeart, Store, UserRound, Users } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import type { MenuEntry } from '@app/types/session'
import { joinFilled, shortenText } from '@app/utilities/valueConvert'
import { usDate } from './dashboardContentUtils'
import type { DashboardMinistry, DashboardParish, DashboardTile, DashboardTileDefinition } from '../types/Dashboard.types'

const COUNT_FORMAT = new Intl.NumberFormat('en-US', { maximumFractionDigits: 0 })

/** A count of records as whole-number text with thousands separators (1,368); the same helper as the Diocese dashboard (candidate for the shared converters). */
export const formatCount = (value: number): string => COUNT_FORMAT.format(value)

/** The figures of the dashboard in the page order: the menu feature each counts, its label and the page it opens (legacy widget 2, P76). */
export const DASHBOARD_TILES: readonly DashboardTileDefinition[] = Object.freeze([
  { featureId: 34, label: 'Mission Parishes', path: '/mission-parishes' },
  { featureId: 5, label: 'Families', path: '/families' },
  { featureId: 6, label: 'Members', path: '/members' },
  { featureId: 40, label: 'Councils', path: '/councils' },
  { featureId: 42, label: 'Associations', path: '/associations' },
  { featureId: 43, label: 'Communities', path: '/communities' },
  { featureId: 100, label: 'Institutions', path: '/institutions' },
])

/** The pages a section's View All opens. */
export const DASHBOARD_PATHS = Object.freeze({ announcements: '/announcements', connectCards: '/connect-cards', councils: '/councils', associations: '/associations', institutions: '/institutions' } as const)

/** The ministry kinds of the dashboard list (`DashboardMinistryResult.Kind`). */
export const DASHBOARD_MINISTRY_KIND = Object.freeze({ council: 1, association: 2 } as const)

/** The figures the server sent, each with its definition, in the page order (a figure the role may not read is not sent). */
export const dashboardTiles = (tiles: readonly DashboardTile[]): (DashboardTileDefinition & { total: number })[] =>
  DASHBOARD_TILES.flatMap((definition) => {
    const tile = tiles.find((item) => item.featureId === definition.featureId)
    return tile ? [{ ...definition, total: tile.total }] : []
  })

/** The address of the parish on one line. */
export const parishAddress = (parish: DashboardParish): string =>
  joinFilled([parish.addressLine1, parish.addressLine2, parish.city, parish.stateName, parish.zipCode, parish.countryName], ', ')

/** The facts of the parish header: the patron, the diocese, the vicariate, the dates, the phone and e-mail. */
export const parishFacts = (parish: DashboardParish) => [
  { id: 'txtDashboardPatron', label: 'Patron', value: parish.patron },
  { id: 'txtDashboardDiocese', label: 'Diocese', value: parish.dioceseName },
  { id: 'txtDashboardVicariate', label: 'Vicariate', value: parish.vicariateName ?? undefined },
  { id: 'txtDashboardStartedOn', label: 'Start Date', value: usDate(parish.startedOn) },
  { id: 'txtDashboardEstablishedOn', label: 'Establishment Date', value: usDate(parish.establishedOn) },
  { id: 'txtDashboardPhone', label: 'Phone', value: parish.mobile },
  { id: 'txtDashboardEmail', label: 'Email', value: parish.email },
]

/** The ministries of one kind, in the order the server sent (by name). */
export const ministriesOfKind = (ministries: readonly DashboardMinistry[], kind: number): DashboardMinistry[] =>
  ministries.filter((ministry) => ministry.kind === kind)

/** The date range of a connect card, for its line. */
export const cardDates = (dateFrom: string, dateTo: string): string => `${usDate(dateFrom)} To ${usDate(dateTo)}`

/** One quick-access shortcut: the menu page it opens (matched by its route in the menu the API sent, so the role's rights decide), its label and icon. */
export interface DashboardShortcutDefinition {
  id: string
  label: string
  path: string
  icon: AppIconComponent
}

/** The parishioner shortcuts in the order shown: only pages the app has a route for, and only those the member's menu holds (the menu the API sent decides, so the rights do); administrative pages are not listed. */
export const MEMBER_SHORTCUTS: readonly DashboardShortcutDefinition[] = Object.freeze([
  { id: 'Profile', label: 'My Profile', path: '/profile', icon: UserRound },
  { id: 'Parish360', label: 'Parish 360 View', path: '/parish-360', icon: Church },
  { id: 'MyRequests', label: 'My Requests', path: '/my-requests', icon: ClipboardCheck },
  { id: 'MassSchedule', label: 'Mass Schedule', path: '/mass-schedule', icon: CalendarClock },
  { id: 'MassRequests', label: 'Mass Requests', path: '/mass-requests', icon: HandHeart },
  { id: 'ParishCalendar', label: 'Parish Calendar', path: '/events', icon: CalendarDays },
  { id: 'DailyReading', label: 'Daily Reading', path: '/daily-readings', icon: BookOpenText },
  { id: 'Ministries', label: 'Ministries', path: '/ministry-groups', icon: Users },
  { id: 'ParishStore', label: 'Parish Store', path: '/virtual-store', icon: Store },
  { id: 'Notifications', label: 'Notifications', path: '/notifications', icon: Bell },
  { id: 'SurveyForm', label: 'Survey Form', path: '/survey-form', icon: ClipboardList },
])

/** The member shortcuts the role's menu holds, in the order of `MEMBER_SHORTCUTS`. An empty menu (prototype mode) gives them all, as `useFeatureAccess` does. */
export const visibleShortcuts = (menu: readonly MenuEntry[]): DashboardShortcutDefinition[] =>
  MEMBER_SHORTCUTS.filter((shortcut) => menu.length === 0 || menu.some((entry) => entry.routePath === shortcut.path))

/** The line under the parish name: a short welcome with the user's first name, or the welcome alone when the name is not known. Neutral on purpose: no time-of-day greeting while no parish time zone is available. */
export const welcomeLine = (fullName: string | null | undefined): string => {
  const first = (fullName ?? '').trim().split(/\s+/)[0] ?? ''
  return first === '' ? 'Welcome. Peace be with you.' : `Welcome, ${first}. Peace be with you.`
}

/** The short preview of the pastor message and whether there is more to read. */
export const pastorPreview = (message: string, maxLength: number): { preview: string; hasMore: boolean } => {
  const preview = shortenText(message, maxLength)
  return { preview, hasMore: preview.endsWith('…') }
}
