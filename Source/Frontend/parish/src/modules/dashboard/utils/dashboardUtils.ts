import { Bell, BookOpenText, CalendarClock, CalendarDays, Church, ClipboardCheck, ClipboardList, HandHeart, Store, UserRound, Users } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import type { MenuEntry } from '@app/types/session'
import { formatDate, isoDatePart, monthName } from '@app/utilities/dateFormat'
import { isRichText, richTextToParagraphs } from '@app/utilities/richText'
import { joinFilled, shortenText } from '@app/utilities/valueConvert'
import type { DashboardInstitutionFigure, DashboardInstitutions, DashboardMinistry, DashboardParish, DashboardTile, DashboardTileDefinition } from '../types/Dashboard.types'

const COUNT_FORMAT = new Intl.NumberFormat('en-US', { maximumFractionDigits: 0 })

/** A count of records as whole-number text with thousands separators (1,368); the same helper as the Diocese dashboard (candidate for the shared converters). */
export const formatCount = (value: number): string => COUNT_FORMAT.format(value)

/** The figures of the dashboard in the page order: the menu feature each counts, its label and the page it opens (legacy widget 2, P76). */
export const DASHBOARD_TILES: readonly DashboardTileDefinition[] = Object.freeze([
  { featureId: 303, label: 'Households', path: '/households' },
  { featureId: 5, label: 'Families', path: '/families' },
  { featureId: 6, label: 'Members', path: '/members' },
  { featureId: 36, label: 'Religious Men', path: '/religious-men' },
  { featureId: 37, label: 'Religious Women', path: '/religious-women' },
  { featureId: 40, label: 'Councils', path: '/councils' },
  { featureId: 42, label: 'Associations', path: '/associations' },
  { featureId: 43, label: 'Communities', path: '/communities' },
  { featureId: 100, label: 'Institutions', path: '/institutions' },
])

/** The figures of the Sacraments card: the entries of each sacramental register (script 942), each opens its register. */
export const DASHBOARD_SACRAMENT_TILES: readonly DashboardTileDefinition[] = Object.freeze([
  { featureId: 9, label: 'Baptism', path: '/baptism' },
  { featureId: 10, label: 'Holy Eucharist', path: '/eucharist' },
  { featureId: 11, label: 'Confirmation', path: '/confirmation' },
  { featureId: 12, label: 'Matrimony', path: '/matrimony' },
  { featureId: 14, label: 'Anointing Of The Sick', path: '/anointing-sick' },
  { featureId: 15, label: 'Bereavement And Funerals', path: '/funerals' },
])

/** The pages a section's View All opens. */
export const DASHBOARD_PATHS = Object.freeze({ announcements: '/announcements', connectCards: '/connect-cards', councils: '/councils', associations: '/associations', institutions: '/institutions' } as const)

/** The ministry kinds of the dashboard list (`DashboardMinistryResult.Kind`). */
export const DASHBOARD_MINISTRY_KIND = Object.freeze({ council: 1, association: 2 } as const)

/** The figures the server sent for one card (`DASHBOARD_TILES` by default), each with its definition, in the page order (a figure the role may not read is not sent). */
export const dashboardTiles = (tiles: readonly DashboardTile[], definitions: readonly DashboardTileDefinition[] = DASHBOARD_TILES): (DashboardTileDefinition & { total: number })[] =>
  definitions.flatMap((definition) => {
    const tile = tiles.find((item) => item.featureId === definition.featureId)
    return tile ? [{ ...definition, total: tile.total }] : []
  })

/** The address of the parish on one line. */
export const parishAddress = (parish: DashboardParish): string =>
  joinFilled([parish.addressLine1, parish.addressLine2, parish.city, parish.stateName, parish.zipCode, parish.countryName], ', ')

/**
 * A parish date as the details show it. The data migration from the legacy system wrote 1900-01-01 into every required parish date it had no value for (Doc/Migration/DataMigration/README.md, `Diocese.ParishList`: "Required values the legacy table
 * lacks: ... dates 1900-01-01"), so that one date is shown as Not Recorded; any other date is shown as it is in the US format, and the stored value is not changed.
 */
export const parishDateText = (value: string | null | undefined): string => (isoDatePart(value) === '1900-01-01' ? 'Not Recorded' : formatDate(value))

/** The facts of the parish identity: the patron, the diocese, the deanery and the two dates. */
export const parishFacts = (parish: DashboardParish) => [
  { id: 'txtDashboardPatron', label: 'Patron', value: parish.patron },
  { id: 'txtDashboardDiocese', label: 'Diocese', value: parish.dioceseName },
  { id: 'txtDashboardVicariate', label: 'Deanery', value: parish.vicariateName ?? undefined },
  { id: 'txtDashboardStartedOn', label: 'Start Date', value: parishDateText(parish.startedOn) },
  { id: 'txtDashboardEstablishedOn', label: 'Establishment Date', value: parishDateText(parish.establishedOn) },
]

/** The contact facts of the parish: the phone and e-mail of the parish, then the parish priest with his e-mail and phone. */
export const parishContactFacts = (parish: DashboardParish) => [
  { id: 'txtDashboardPhone', label: 'Phone', value: parish.mobile },
  { id: 'txtDashboardEmail', label: 'Email', value: parish.email },
  { id: 'txtDashboardPastor', label: 'Parish Priest', value: parish.pastorName ?? undefined },
  { id: 'txtDashboardPastorEmail', label: 'Parish Priest Email', value: parish.pastorEmail ?? undefined },
  { id: 'txtDashboardPastorPhone', label: 'Parish Priest Phone', value: parish.pastorMobile ?? undefined },
]

/** The ministries of one kind, in the order the server sent (by name). */
export const ministriesOfKind = (ministries: readonly DashboardMinistry[], kind: number): DashboardMinistry[] =>
  ministries.filter((ministry) => ministry.kind === kind)

/** The month (three capital letters) and the day number of a date for a calendar-style tile (`DEC`, `15`); blank parts when there is no date. */
export const dateTileParts = (value: string | null | undefined): { month: string; day: string } => {
  const [, month, day] = isoDatePart(value).split('-').map(Number)
  return month === undefined || day === undefined ? { month: '', day: '' } : { month: monthName(month, 'short').toUpperCase(), day: String(day) }
}

/** The date range of a connect card, for its line. */
export const cardDates = (dateFrom: string, dateTo: string): string => `${formatDate(dateFrom)} To ${formatDate(dateTo)}`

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
  { id: 'ParishCalendar', label: 'Parish Calendar', path: '/parish-calendar', icon: CalendarDays },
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

/** The short preview of the pastor message paragraphs, joined with a space so no two words run together, and whether there is more to read. */
export const pastorPreview = (paragraphs: readonly string[], maxLength: number): { preview: string; hasMore: boolean } => {
  const preview = shortenText(paragraphs.join(' '), maxLength)
  return { preview, hasMore: preview.endsWith('…') }
}

/** The route of the Institution Report (menu feature 128): the Institutions card opens it and shows only to a role that may read it. */
export const INSTITUTION_REPORT_PATH = '/institution-report'

/** The relation, status and owner figures of the Institutions card (from the API only; nothing is computed but the labels). */
export const toInstitutionFigures = (data: DashboardInstitutions): DashboardInstitutionFigure[] => [
  { key: 'total', label: 'Institutions', value: data.total },
  { key: 'owned', label: 'Owned', value: data.owned },
  { key: 'locatedIn', label: 'Located In', value: data.locatedIn },
  { key: 'supported', label: 'Supported', value: data.supported },
  { key: 'active', label: 'Active', value: data.active },
  { key: 'closed', label: 'Closed', value: data.closed },
  { key: 'dioceseOwned', label: 'Diocese Owned', value: data.dioceseOwned },
  { key: 'parishOwned', label: 'Parish Owned', value: data.parishOwned },
  { key: 'congregationOwned', label: 'Congregation Owned', value: data.congregationOwned },
  { key: 'independentOwned', label: 'Independent Catholic', value: data.independentOwned },
]

/** The type figures of the Institutions card: the top types of the API, then "Other". */
export const toInstitutionTypeFigures = (data: DashboardInstitutions): DashboardInstitutionFigure[] =>
  data.types.map((type) => ({ key: type.institutionTypeId === null ? 'other' : `type${String(type.institutionTypeId)}`, label: type.institutionTypeName, value: type.institutionCount }))

/** The first name of the signed-in user (`Nelson A` gives `Nelson`); `''` when the name is not known. */
export const firstNameOf = (fullName: string | null | undefined): string => (fullName ?? '').trim().split(/\s+/)[0] ?? ''


/** The block-level tags of a rich-text message; each one ends a line so the words either side of it never run together. */
const BLOCK_TAGS = 'p, div, h1, h2, h3, h4, h5, h6, li, blockquote, br'

/** The lines of a saved message: plain text as its non-blank lines; rich text with a line break at every block element and `<br>`, so text written outside any block (`Hello<h2>Title</h2>`) is kept and no two words run together. */
const messageLines = (message: string): string[] => {
  if (!isRichText(message)) return richTextToParagraphs(message)
  const body = new DOMParser().parseFromString(message, 'text/html').body
  body.querySelectorAll(BLOCK_TAGS).forEach((element) => {
    element.before('\n')
    element.after('\n')
  })
  return (body.textContent ?? '').split('\n').map((line) => line.replace(/\s+/g, ' ').trim()).filter((line) => line !== '')
}

/**
 * The parts of a saved pastor message: the title (the first heading of the rich text, else the given fallback) and the paragraphs of the rest. Every line of the message is kept: a message that is only a heading keeps it as its text
 * (and the fallback title), so a saved message is never reported as empty.
 */
export const pastorMessageParts = (message: string, fallbackTitle: string): { title: string; paragraphs: string[] } => {
  const lines = messageLines(message)
  const headingText = isRichText(message) ? ((new DOMParser().parseFromString(message, 'text/html').body.querySelector('h1, h2, h3')?.textContent ?? '').replace(/\s+/g, ' ').trim()) : ''
  const at = headingText === '' ? -1 : lines.indexOf(headingText)
  const rest = at < 0 ? lines : lines.filter((_, index) => index !== at)
  if (at >= 0 && rest.length === 0) return { title: fallbackTitle, paragraphs: lines }
  return { title: at >= 0 ? headingText : fallbackTitle, paragraphs: rest }
}
