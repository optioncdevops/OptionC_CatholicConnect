import type { TableState } from '@app/components/dataTable'
import type { FieldOption } from '@app/components/formControls'
import type { RowListItem } from '@app/components/workspace'
import { formatDate, formatUtcDateTime, isoDatePart, monthName } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, intToText, joinFilled, shortenText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  InvitationInput, InviteFormValues, InviteJob, InviteJobQuery, SentInvitationFilters, SentInvitationQuery, SentInvitationRow, TalentFilters, TalentInvitation, TalentJobOption,
  TalentJobQuery, TalentLookup, TalentOwnPlace, TalentPlaceChoice, TalentPlaceOption, TalentPlaceQuery, TalentPreferences, TalentProfile, TalentProfileSnapshot, TalentQuery, TalentRow,
} from '../types/Talent.types'
import {
  DEFAULT_SENT_SORT, DEFAULT_TALENT_SORT, INVITATION_STATUS, INVITATION_STATUS_OPTIONS, INVITE_REASON_OPTIONS, PLACE_KIND_OPTIONS, TALENT_LIMITS, TALENT_REACH,
} from '../validators/Talent.validator'

/** The routes of the module (rule F-22: the person's id travels in `location.state`, never in the address). */
export const TALENT_PATHS = Object.freeze({ search: '/talent-search', profile: '/talent-profile' } as const)

/** A positive id read from the `{ id }` of `location.state`, or `undefined`. */
export const idFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  const value: unknown = (state as Record<string, unknown>).id
  return typeof value === 'number' ? toPositiveInt(String(value)) : undefined
}

/** A UTC instant as display text in the viewer's zone (`-` when empty). */
export const instantText = (value: string | null | undefined): string => formatUtcDateTime(value)

/** The table state with the page size within the API's maximum (50). */
export const withinPageSize = (state: TableState): TableState => ({ ...state, pageSize: Math.min(state.pageSize, TALENT_LIMITS.pageSizeMax) })

/** The trimmed search of a table, at most 100 characters, or `undefined`. */
const searchOf = (state: TableState): string | undefined => emptyToUndefined(shortenText(emptyToUndefined(state.search) ?? '', TALENT_LIMITS.search))

/** The ids of a multi select, at most `max`, or `undefined` when none is chosen. */
const toIds = (values: readonly string[], max: number): number[] | undefined => {
  const ids = values.map((value) => toPositiveInt(value)).filter((id): id is number => id !== undefined).slice(0, max)
  return ids.length > 0 ? ids : undefined
}

/** The options of a fixed list. */
export const lookupOptions = (items: readonly TalentLookup[] | undefined): FieldOption[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: item.name }))

//#region Search
/** The filters of a new search: anywhere in the reach, no skill or type, best match. */
export const INITIAL_TALENT_FILTERS: TalentFilters = Object.freeze({ placeKind: '', place: null, skillIds: [], employmentTypeIds: [], workplaceTypeIds: [], sortBy: DEFAULT_TALENT_SORT })

/** The query of Talent Search: the keywords, the place (both or neither), the lists within their limits and the page. */
export const toTalentQuery = (filters: TalentFilters, state: TableState): TalentQuery => ({
  search: searchOf(state),
  placeKind: filters.place?.kind,
  placeId: filters.place?.id,
  skillIds: toIds(filters.skillIds, TALENT_LIMITS.skillsMax),
  employmentTypeIds: toIds(filters.employmentTypeIds, TALENT_LIMITS.employmentTypesMax),
  workplaceTypeIds: toIds(filters.workplaceTypeIds, TALENT_LIMITS.workplaceTypesMax),
  pageNumber: state.pageIndex + 1,
  pageSize: Math.min(state.pageSize, TALENT_LIMITS.pageSizeMax),
  sortBy: filters.sortBy,
})

/** True when a filter other than the sort is set (the Clear Filters button). */
export const hasTalentFilters = (filters: TalentFilters): boolean =>
  filters.place !== null || filters.placeKind !== '' || filters.skillIds.length > 0 || filters.employmentTypeIds.length > 0 || filters.workplaceTypeIds.length > 0

/** The word of a place kind (`Diocese`, `Deanery`, `Parish`), or `''`. */
export const placeKindName = (kind: number): string => PLACE_KIND_OPTIONS.find((option) => option.value === idToText(kind))?.label ?? ''

/** The value of an own place in the Where select (`2-15`: kind and id). */
const ownPlaceValue = (place: Pick<TalentOwnPlace, 'kind' | 'id'>): string => `${idToText(place.kind)}-${idToText(place.id)}`

/** The options of a Parish Poster's own places (the parish, its deanery, its diocese). */
export const ownPlaceOptions = (places: readonly TalentOwnPlace[] | undefined): FieldOption[] =>
  (places ?? []).map((place) => ({ value: ownPlaceValue(place), label: place.name, description: placeKindName(place.kind) }))

/** The chosen own place of the Where select, or null. */
export const ownPlaceChoice = (places: readonly TalentOwnPlace[] | undefined, value: string | null): TalentPlaceChoice | null => {
  const place = (places ?? []).find((item) => ownPlaceValue(item) === value)
  return place ? { kind: place.kind, id: place.id, name: place.name } : null
}

/** The select value of the chosen own place (`''` none). */
export const ownPlaceSelected = (place: TalentPlaceChoice | null): string => (place ? ownPlaceValue(place) : '')

/** The query of the Where picker: one kind, the name search, the first page; `undefined` while no kind is chosen. */
export const toTalentPlaceQuery = (placeKind: string, search: string): TalentPlaceQuery | undefined => {
  const kind = toPositiveInt(placeKind)
  return kind === undefined ? undefined : { placeKind: kind, search: emptyToUndefined(search), pageNumber: 1, pageSize: TALENT_LIMITS.pickerSize }
}

/** The options of the Where picker; the chosen place stays an option when the search does not list it. */
export const placePickerOptions = (places: readonly TalentPlaceOption[] | undefined, chosen: TalentPlaceChoice | null): FieldOption[] => {
  const options: FieldOption[] = (places ?? []).map((place) => ({ value: idToText(place.placeId), label: place.name, description: place.parentName ?? undefined }))
  if (chosen && !options.some((option) => option.value === idToText(chosen.id))) options.unshift({ value: idToText(chosen.id), label: chosen.name })
  return options
}

/** The chosen place of the Where picker (its name from the listed options), or null. */
export const placePickerChoice = (placeKind: string, value: string | null, options: readonly FieldOption[]): TalentPlaceChoice | null => {
  const kind = toPositiveInt(placeKind)
  const id = toPositiveInt(value ?? '')
  if (kind === undefined || id === undefined) return null
  return { kind, id, name: options.find((option) => option.value === idToText(id))?.label ?? '' }
}

/** At most `max` values of a multi select: a choice beyond the limit is not taken. */
export const withinMax = (values: string[], current: string[], max: number): string[] => (values.length > max ? current : values)

/** The row id of the table. */
export const talentRowId = (row: TalentRow): string => idToText(row.id)

/** The person's name. */
export const talentName = (row: Pick<TalentRow, 'firstName' | 'lastName'>): string => joinFilled([row.firstName, row.lastName], ' ')

/** The reach tag (`Lives Here`, `Would Work Here`). */
export const reachText = (reach: number): string => (reach === TALENT_REACH.livesHere ? 'Lives Here' : 'Would Work Here')

/** The badge tone of the reach tag. */
export const reachTone = (reach: number): 'success' | 'info' => (reach === TALENT_REACH.livesHere ? 'success' : 'info')

/** The skills of a row as one line (the matched ones first, as the API sends them). */
export const skillsText = (row: TalentRow): string => row.skills.join(', ')

/** What the person wants as one line: the employment types, then the workplace types. */
export const wantsText = (row: TalentRow): string => joinFilled([row.employmentTypeNames.join(', '), row.workplaceTypeNames.join(', ')], ' | ')

/** A count as text. */
export const countText = (value: number): string => intToText(value)
//#endregion

//#region Profile
/** The first letter of an object key in lower case (`FirstName` -> `firstName`): the profile may come as stored (the 723 SELECT) or as camelCase. */
const camelKey = (key: string): string => (key === '' ? key : `${key.charAt(0).toLowerCase()}${key.slice(1)}`)

/** A JSON value with every object key in camelCase. */
const camelKeys = (value: unknown): unknown => {
  if (Array.isArray(value)) return value.map(camelKeys)
  if (typeof value === 'object' && value !== null) return Object.fromEntries(Object.entries(value).map(([key, item]) => [camelKey(key), camelKeys(item)]))
  return value
}

/** The profile of the answer with camelCase keys (null when the API sent none). */
export const toTalentSnapshot = (detail: TalentProfile): TalentProfileSnapshot | null => (detail.profile ? (camelKeys(detail.profile) as TalentProfileSnapshot) : null)

/** A month of the profile as `Mar 2024`, '' when there is none. */
const monthText = (value: string | null | undefined): string => {
  const date = isoDatePart(value)
  return date === '' ? '' : `${monthName(toPositiveInt(date.slice(5, 7)) ?? 0, 'short')} ${date.slice(0, 4)}`
}

/** A period `Mar 2020 - Present` ('' when there is no start). */
const periodText = (start: string, end: string, openEnd: string): string => (start === '' ? end : `${start} - ${end === '' ? openEnd : end}`)

/** One item of a profile list as the profile view shows it. */
export interface SnapshotItemView {
  key: string
  title: string
  subtitle: string
  description: string
}

/** The profile as the profile view shows it (the `SnapshotView` of `hiring/applicants`, without the e-mail fact). */
export interface SnapshotView {
  facts: { key: string; label: string; value: string }[]
  about: string
  experiences: SnapshotItemView[]
  education: SnapshotItemView[]
  certifications: SnapshotItemView[]
  skills: string
  languages: string
  badges: string[]
}

/** The profile as the profile view shows it (the `toSnapshotView` of `hiring/applicants` without the e-mail: D7-5). */
export const toSnapshotView = (snapshot: TalentProfileSnapshot): SnapshotView => ({
  facts: [
    { key: 'Name', label: 'Name', value: joinFilled([snapshot.firstName, snapshot.lastName], ' ') },
    { key: 'Headline', label: 'Headline', value: snapshot.headline ?? '' },
    { key: 'Diocese', label: 'Diocese', value: snapshot.dioceseName ?? '' },
    { key: 'Deanery', label: 'Deanery', value: snapshot.vicariateName ?? '' },
    { key: 'Parish', label: 'Parish', value: snapshot.parishName ?? '' },
    { key: 'Organization', label: 'Organization', value: snapshot.organizationName ?? '' },
  ],
  about: snapshot.about ?? '',
  experiences: (snapshot.experiences ?? []).map((item, index) => ({
    key: `Experience${String(index + 1)}`,
    title: joinFilled([item.title, item.organization], ' - '),
    subtitle: joinFilled([periodText(monthText(item.startMonth), monthText(item.endMonth), 'Present'), item.location], ' | '),
    description: item.description ?? '',
  })),
  education: (snapshot.education ?? []).map((item, index) => ({
    key: `Education${String(index + 1)}`,
    title: joinFilled([item.qualification, item.field, item.school], ' - '),
    subtitle: joinFilled([item.educationLevel, periodText(intToText(item.startYear), intToText(item.endYear), '')], ' | '),
    description: '',
  })),
  certifications: (snapshot.certifications ?? []).map((item, index) => ({
    key: `Certification${String(index + 1)}`,
    title: joinFilled([item.name, item.issuer], ' - '),
    subtitle: joinFilled([monthText(item.issuedMonth), item.expiresMonth ? `Expires ${monthText(item.expiresMonth)}` : '', item.link], ' | '),
    description: item.description ?? '',
  })),
  skills: (snapshot.skills ?? []).map((skill) => skill.name ?? '').filter((name) => name !== '').join(', '),
  languages: (snapshot.languages ?? []).map((language) => joinFilled([language.name, language.level ? `(${language.level})` : ''], ' ')).join(', '),
  badges: (snapshot.badges ?? []).map((badge) => badge.label ?? '').filter((label) => label !== ''),
})

/** The line under the reach tag: when the profile was last updated. */
export const updatedText = (value: string | null | undefined): string => `Profile updated ${instantText(value)}`

/** The person's name of the profile. */
export const profileName = (snapshot: TalentProfileSnapshot | null): string => joinFilled([snapshot?.firstName, snapshot?.lastName], ' ')

/** The names of wanted types as one line. */
const wantedNames = (items: readonly string[] | undefined): string => (items ?? []).filter((name) => name !== '').join(', ')

/** What the person wants as facts: employment types, workplace types. */
export const wantedFacts = (preferences: TalentPreferences | null): { key: string; label: string; value: string }[] => [
  { key: 'EmploymentTypes', label: 'Employment Types', value: wantedNames(preferences?.employmentTypes) },
  { key: 'WorkplaceTypes', label: 'Workplace Types', value: wantedNames(preferences?.workplaceTypes) },
]

/** The Places I Would Work as rows: the name, then the kind and the parent. */
export const wantedPlaceItems = (preferences: TalentPreferences | null): RowListItem[] =>
  (preferences?.places ?? []).map((place, index) => ({ id: String(index + 1), primary: place.name, secondary: joinFilled([placeKindName(place.kind), place.parentName], ' | ') }))

/** The word of an invitation status (`Pending` ... `Closed`), or `''`. */
export const invitationStatusName = (status: number): string => INVITATION_STATUS_OPTIONS.find((option) => option.value === idToText(status))?.label ?? ''

/** The badge tone of an invitation status. */
export const invitationStatusTone = (status: number): 'primary' | 'success' | 'warning' | 'neutral' => {
  if (status === INVITATION_STATUS.applied) return 'success'
  if (status === INVITATION_STATUS.notInterested) return 'warning'
  if (status === INVITATION_STATUS.withdrawn || status === INVITATION_STATUS.closed) return 'neutral'
  return 'primary'
}

/** The unit's invitations to the person as rows: the job, then the status and when it was sent. */
export const invitationItems = (invitations: readonly TalentInvitation[]): RowListItem[] =>
  invitations.map((invitation) => ({ id: idToText(invitation.id), primary: invitation.jobTitle, secondary: joinFilled([invitationStatusName(invitation.status), instantText(invitation.sentAt)], ' | ') }))
//#endregion

//#region Invite
/** An empty invite form. */
export const EMPTY_INVITE: InviteFormValues = Object.freeze({ jobId: '', message: '' })

/** The query of the invite form's jobs: the person, the title search, the first page. */
export const toInviteJobQuery = (seekerId: number, search: string): InviteJobQuery => ({ seekerId, search: emptyToUndefined(shortenText(search, TALENT_LIMITS.search)), pageNumber: 1, pageSize: TALENT_LIMITS.pickerSize })

/** The word of why a job cannot be chosen, or `''`. */
const inviteReasonName = (reason: number): string => INVITE_REASON_OPTIONS.find((option) => option.value === idToText(reason))?.label ?? ''

/** The options of the invite form's job select: a job that cannot be chosen is disabled with its reason; else the closing date. */
export const inviteJobOptions = (jobs: readonly InviteJob[] | undefined): FieldOption[] =>
  (jobs ?? []).map((job) => ({
    value: idToText(job.jobId),
    label: job.title,
    disabled: !job.canInvite,
    description: job.canInvite ? joinFilled([job.hiringName, job.closingDate ? `Closes ${formatDate(isoDatePart(job.closingDate))}` : ''], ' | ') : inviteReasonName(job.reason),
  }))

/** The body of Invite To Apply: the trimmed note, null when empty. */
export const toInvitationInput = (seekerId: number, v: InviteFormValues): InvitationInput => ({
  seekerId,
  jobId: toPositiveInt(v.jobId) ?? 0,
  message: emptyToUndefined(v.message) ?? null,
})
//#endregion

//#region Sent
/** The filters of a new list: every job and status, newest first. */
export const INITIAL_SENT_FILTERS: SentInvitationFilters = Object.freeze({ jobId: '', status: '', sortBy: DEFAULT_SENT_SORT })

/** The query of Sent Invitations. */
export const toSentQuery = (filters: SentInvitationFilters, state: TableState): SentInvitationQuery => ({
  jobId: toPositiveInt(filters.jobId),
  status: toPositiveInt(filters.status),
  search: searchOf(state),
  pageNumber: state.pageIndex + 1,
  pageSize: Math.min(state.pageSize, TALENT_LIMITS.pageSizeMax),
  sortBy: filters.sortBy,
})

/** The query of the job picker: the title search, newest first. */
export const toJobPickerQuery = (search: string): TalentJobQuery => ({ pageNumber: 1, pageSize: TALENT_LIMITS.pickerSize, search: emptyToUndefined(search), sortBy: 'CreatedAt', sortDescending: true })

/** The options of the job picker; the chosen job stays an option when the search does not list it (its title kept by the page). */
export const jobPickerOptions = (jobs: readonly TalentJobOption[] | undefined, chosen: FieldOption | null): FieldOption[] => {
  const options = (jobs ?? []).map((job) => ({ value: idToText(job.id), label: job.title }))
  if (chosen && !options.some((option) => option.value === chosen.value)) options.unshift(chosen)
  return options
}

/** The row id of the table. */
export const sentRowId = (row: SentInvitationRow): string => idToText(row.id)
//#endregion
