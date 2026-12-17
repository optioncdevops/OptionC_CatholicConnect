import type { PagedResult } from '@app/api/unwrapEnvelope'
import { formatClockTime, formatDate, isoDatePart, isoTimePart, monthName } from '@app/utilities/dateFormat'
import { digitsOnly, formatUsPhone } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, intToText, joinFilled, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  CommunityDirectoryCouncilMember,
  CommunityDirectoryMeeting,
  CommunityDirectoryMinistry,
  CommunityDirectoryMinistryKind,
  CommunityDirectoryResultType,
  CommunityDirectorySchool,
  CommunityDirectorySummary,
  CommunityDirectoryTab,
  DirectoryContact,
  DirectoryContactFormValues,
  DirectoryContactInput,
  DirectoryContactOption,
  DirectoryContactUpdateInput,
  MinistryInterestFormValues,
  MinistryInterestInput,
} from '../types/CommunityDirectory.types'

/** The page title: the heading, and the title of every alert of the page. */
export const COMMUNITY_DIRECTORY_PAGE_TITLE = 'Community Directory'

/** The route of the Communication Center, where a Message button of the directory opens New Message. */
export const COMMUNICATION_CENTER_PATH = '/communication-center'

/**
 * The route state a Message button sends to the Communication Center (`messageTo`: the person New Message is addressed to). The Communication Center reads the
 * same shape (its `CommunicationCenterRouteState`); modules do not import each other, so the shape is written in both.
 */
export const messageRouteState = (userId: number | null, name: string, subject?: string) => ({ messageTo: { userId, name, subject } })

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

/** The term of a council member: "01/01/2026 – 12/31/2027", "Since 01/01/2026" without an end, "Until 12/31/2027" without a start, "-" without either. */
export const termText = (member: CommunityDirectoryCouncilMember): string => {
  if (member.dateFrom && member.dateTo) return `${formatDate(member.dateFrom)} – ${formatDate(member.dateTo)}`
  if (member.dateFrom) return `Since ${formatDate(member.dateFrom)}`
  if (member.dateTo) return `Until ${formatDate(member.dateTo)}`
  return '-'
}

/** A phone number for display: ten US digits as "(513) 863-4963"; any other number (an extension, an international number) as it was entered. */
export const phoneText = (phone: string | null | undefined): string | null =>
  phone && digitsOnly(phone).length === 10 ? formatUsPhone(phone) : (phone ?? null)

/** The label of a search hit's kind. */
export const RESULT_TYPE_LABELS: Readonly<Record<CommunityDirectoryResultType, string>> = {
  family: 'Household',
  staff: 'Parish Staff',
  association: 'Ministry',
  council: 'Parish Council',
  community: 'Group',
}

/** The badge of a teacher of the signed-in user's children: "Your Child's Class: Emily" (several names: "Your Children's Class"). */
export const childClassText = (childNames: string): string => `${childNames.includes(',') ? "Your Children's Class" : "Your Child's Class"}: ${childNames}`

/** The route of the Community Directory (the "Who to contact for..." pages return to it and read its right). */
export const COMMUNITY_DIRECTORY_PATH = '/community-directory'

/** The routes of the "Who to contact for..." pages (not menu entries: opened from the Parish tab by a Read/Write role). */
export const DIRECTORY_CONTACTS_PATH = '/directory-contacts'
export const ADD_DIRECTORY_CONTACT_PATH = '/add-directory-contact'
export const EDIT_DIRECTORY_CONTACT_PATH = '/edit-directory-contact'

/** The titles of the list and the form page (the toast titles too). */
export const DIRECTORY_CONTACTS_PAGE_TITLE = 'Who To Contact For'
export const DIRECTORY_CONTACT_FORM_TITLE = 'Contact Topic Details'

/** The id the edit screen received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const contactIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The secondary line of a topic: the contact, the phone and the e-mail. */
export const contactDetailText = (contact: Pick<DirectoryContact, 'contactName' | 'phone' | 'email'>): string => joinFilled([contact.contactName, contact.phone, contact.email], ' · ')

/** The options of the Message To select: the name and the role. */
export const contactPersonOptions = (people: readonly DirectoryContactOption[]) =>
  people.map((person) => ({ value: idToText(person.id), label: joinFilled([person.name, person.roleName], ' · ') }))

/** A new form: nothing typed, display order 0. */
export const emptyDirectoryContact = (): DirectoryContactFormValues => ({ topic: '', contactName: '', phone: '', email: '', messageUserId: '', sortOrder: '0' })

/** Fills the edit form from the API row (a missing text is an empty field). */
export const toDirectoryContactFormValues = (contact: DirectoryContact): DirectoryContactFormValues => ({
  topic: contact.topic,
  contactName: contact.contactName,
  phone: contact.phone ?? '',
  email: contact.email ?? '',
  messageUserId: idToText(contact.messageUserId),
  sortOrder: intToText(contact.sortOrder),
})

/** The JSON body of an add: the trimmed texts (a blank optional one left out), the message person and the order as numbers. */
export const toDirectoryContactInput = (v: DirectoryContactFormValues): DirectoryContactInput => ({
  topic: v.topic.trim(),
  contactName: v.contactName.trim(),
  phone: emptyToUndefined(v.phone),
  email: emptyToUndefined(v.email),
  messageUserId: toPositiveInt(v.messageUserId),
  sortOrder: toNumberOrUndefined(v.sortOrder) ?? 0,
})

/** The JSON body of an update: the add body plus the id. */
export const toDirectoryContactUpdateInput = (id: number, v: DirectoryContactFormValues): DirectoryContactUpdateInput => ({ ...toDirectoryContactInput(v), id })

/** The tab another page asks for in `location.state` (`{ tab }`), or Parish when none is asked for. */
export const directoryTabFromState = (state: unknown): CommunityDirectoryTab => {
  if (typeof state !== 'object' || state === null || !('tab' in state)) return 'parish'
  return COMMUNITY_DIRECTORY_TABS.find((item) => item.key === state.tab)?.key ?? 'parish'
}

/** The title of the "I'm Interested" dialog. */
export const ministryInterestTitle = (name: string): string => `Interested In ${name}?`

/** The JSON body of an "I'm Interested": the ministry and the trimmed note (left out when blank). */
export const toMinistryInterestInput = (ministry: Pick<CommunityDirectoryMinistry, 'id' | 'kind'>, v: MinistryInterestFormValues): MinistryInterestInput => ({
  kind: ministry.kind,
  ministryId: ministry.id,
  note: emptyToUndefined(v.note),
})

/** The name a Message to the head of an association or group is addressed to ("Head Of Music Ministry"). */
export const ministryHeadName = (name: string): string => `Head Of ${name}`

/** The To name of an association's Message when its head does not sign in: the message goes to the parish office ("Parish Office (Music Ministry)"). */
export const ministryOfficeName = (name: string): string => `Parish Office (${name})`

/** The subject an association's Message starts with ("About Music Ministry"). */
export const ministryMessageSubject = (name: string): string => `About ${name}`

/** The role and term of a council member on one line: "President · Since 01/01/2025". */
export const councilMemberDetail = (member: CommunityDirectoryCouncilMember): string => joinFilled([member.roleName, termText(member)], ' · ')

/** The month of a meeting for its date tile: "DEC" (from the date text, never shifted by a time zone). */
export const meetingMonthText = (startsAt: string): string => monthName(toNumberOrUndefined(isoDatePart(startsAt).slice(5, 7)) ?? 1, 'short').toUpperCase()

/** The day of a meeting for its date tile: "15". */
export const meetingDayText = (startsAt: string): string => String(toNumberOrUndefined(isoDatePart(startsAt).slice(8, 10)) ?? '')

/** The second line of a meeting: its name, time and place ("Budget Review · 7:00 PM · Parish Hall"). */
export const meetingDetailText = (meeting: CommunityDirectoryMeeting): string => joinFilled([meeting.name, formatClockTime(isoTimePart(meeting.startsAt)), meeting.venue], ' · ')

/** The route of the Parish page (the full parish profile), opened from the parish card of the Parish tab. */
export const PARISH_PROFILE_PATH = '/parish'

/** The To name of "Message The Office": New Message goes to the parish office. */
export const PARISH_OFFICE_NAME = 'Parish Office'

/**
 * The route state of "Message The School Office": to the first leader of the school who signs in, else to the parish office; the To name is "{School} Office"
 * and the subject "About {School}" in both cases.
 */
export const schoolOfficeMessageState = (school: Pick<CommunityDirectorySchool, 'name' | 'staff'>) =>
  messageRouteState(school.staff.find((person) => person.isLeader && person.messageUserId !== null)?.messageUserId ?? null, `${school.name} Office`, `About ${school.name}`)
