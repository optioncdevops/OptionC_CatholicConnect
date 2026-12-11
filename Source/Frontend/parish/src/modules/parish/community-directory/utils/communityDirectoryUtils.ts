import type { PagedResult } from '@app/api/unwrapEnvelope'
import { formatClockTime, formatDate } from '@app/utilities/dateFormat'
import { intToText, joinFilled } from '@app/utilities/valueConvert'
import type {
  CommunityDirectoryCouncilMember,
  CommunityDirectoryMassTime,
  CommunityDirectoryMinistryKind,
  CommunityDirectoryResultType,
  CommunityDirectorySummary,
  CommunityDirectoryTab,
} from '../types/CommunityDirectory.types'

/** The page title: the heading, and the title of every alert of the page. */
export const COMMUNITY_DIRECTORY_PAGE_TITLE = 'Community Directory'

/** Rows read per "Show More" (within the API maximum of 100). */
export const COMMUNITY_DIRECTORY_PAGE_SIZE = 24

/** One tab of the Community Directory: its id, label, the count it shows and, for a ministry tab, the kind the API lists. */
export interface CommunityDirectoryTabInfo {
  key: CommunityDirectoryTab
  id: string
  label: string
  countKey?: keyof CommunityDirectorySummary
  kind?: CommunityDirectoryMinistryKind
}

/** The directory tabs in the order of the design: the parish, its households, ministries, staff, council, school and groups. */
export const COMMUNITY_DIRECTORY_TABS: readonly CommunityDirectoryTabInfo[] = [
  { key: 'parish', id: 'tabDirectoryParish', label: 'Parish' },
  { key: 'members', id: 'tabDirectoryMembers', label: 'Members', countKey: 'familyCount' },
  { key: 'ministries', id: 'tabDirectoryMinistries', label: 'Ministries', countKey: 'associationCount', kind: 1 },
  { key: 'staff', id: 'tabDirectoryStaff', label: 'Parish Staff', countKey: 'staffCount' },
  { key: 'council', id: 'tabDirectoryCouncil', label: 'Parish Council', countKey: 'councilCount' },
  { key: 'school', id: 'tabDirectorySchool', label: 'School' },
  { key: 'groups', id: 'tabDirectoryGroups', label: 'Groups', countKey: 'communityCount', kind: 4 },
]

/** The page number after the last loaded page, or `undefined` when every row is loaded. */
export const nextPageOf = <T>(page: PagedResult<T>): number | undefined =>
  page.pageNumber * page.pageSize < page.totalCount ? page.pageNumber + 1 : undefined

/** "1 member" or "4 members". */
export const memberCountText = (count: number): string => (count === 1 ? '1 member' : `${intToText(count)} members`)

/** The household title of a family card ("The Johnson Family"). */
export const familyTitle = (name: string): string => `The ${name} Family`

/** One address line from its parts, blanks left out. */
export const addressText = (parts: readonly (string | null | undefined)[]): string => joinFilled(parts)

/** A Mass time as one line: "Daily · Monday, Tuesday · 7:00 AM · English". */
export const massTimeText = (mass: CommunityDirectoryMassTime): string =>
  joinFilled([mass.typeName, mass.days, formatClockTime(mass.startsAt), mass.languageName], ' · ')

/** The term of a council member ("01/01/2026 – 12/31/2027", or the start or end alone). */
export const termText = (member: CommunityDirectoryCouncilMember): string => joinFilled([formatDate(member.dateFrom), formatDate(member.dateTo)], ' – ')

/** The label of a search hit's kind. */
export const RESULT_TYPE_LABELS: Readonly<Record<CommunityDirectoryResultType, string>> = {
  family: 'Household',
  staff: 'Parish Staff',
  association: 'Ministry',
  council: 'Parish Council',
  community: 'Group',
}
