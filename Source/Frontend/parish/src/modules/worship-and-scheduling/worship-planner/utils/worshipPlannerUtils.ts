import { isSunday, parseISO } from 'date-fns'
import type { TableState } from '@app/components/dataTable'
import { formatClockTime, isoDatePart, toApiTime, toInputTime } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  RehearsalFormValues, RehearsalInput, RehearsalRow, WorshipItem, WorshipItemFormValues, WorshipItemInput, WorshipLookup, WorshipMemberFormRow,
  OfficeTimingFormRow, WorshipDefaultTimes, WorshipService, WorshipServiceFormValues, WorshipServiceInput, WorshipServiceQuery, WorshipServiceRouteState, WorshipServiceTab,
  WorshipSetting, WorshipSettingFormValues, WorshipSettingInput, WorshipTeam, WorshipTeamBaseInput, WorshipTeamFormValues, WorshipTeamRouteState,
  WorshipServiceCardSort, WorshipServiceListView,
} from '../types/WorshipPlanner.types'
import { REHEARSAL_STATUS_OPTIONS, WORSHIP_ITEM_STATUS_OPTIONS } from '../validators/WorshipPlanner.validator'

/** The two views of Worship Services, cards first (the default view). */
export const WORSHIP_SERVICE_LIST_VIEWS: readonly { key: WorshipServiceListView; label: string }[] = Object.freeze([
  { key: 'cards', label: 'Cards' },
  { key: 'table', label: 'Table' },
])

/** The orders of the card view (the table sorts by its column headers instead); with none chosen the API lists the latest service first. */
export const WORSHIP_SERVICE_CARD_SORTS: readonly WorshipServiceCardSort[] = Object.freeze([
  { value: 'latest', label: 'Latest Date First', sorting: { id: 'serviceDate', desc: true } },
  { value: 'earliest', label: 'Earliest Date First', sorting: { id: 'serviceDate', desc: false } },
  { value: 'title', label: 'Service Title', sorting: { id: 'title', desc: false } },
])

/** The card-view order that matches the table state, or `''` for the API's default order. */
export const worshipServiceCardSortValue = (state: TableState): string => {
  const current = state.sorting[0]
  return WORSHIP_SERVICE_CARD_SORTS.find((option) => option.sorting.id === current?.id && option.sorting.desc === current.desc)?.value ?? ''
}

const positive = (value: unknown): number | undefined => (typeof value === 'number' ? toPositiveInt(String(value)) : undefined)
const TABS: WorshipServiceTab[] = ['details', 'teams', 'schedules', 'rehearsals']

/** The state the service form received (`{ id }`, `{ sourceId }`, the tab), or an empty state. */
export const worshipServiceStateFrom = (state: unknown): WorshipServiceRouteState => {
  if (typeof state !== 'object' || state === null) return {}
  const tab = 'tab' in state ? TABS.find((item) => item === state.tab) : undefined
  return { id: 'id' in state ? positive(state.id) : undefined, sourceId: 'sourceId' in state ? positive(state.sourceId) : undefined, tab }
}

/** The state the team form received (`{ serviceId, id }`), or an empty state (a new parish-level team). */
export const worshipTeamStateFrom = (state: unknown): WorshipTeamRouteState => {
  if (typeof state !== 'object' || state === null) return {}
  return { serviceId: 'serviceId' in state ? positive(state.serviceId) : undefined, id: 'id' in state ? positive(state.id) : undefined }
}

/** Where a team form returns: the Teams tab of its service, or the Teams And Roles page. */
export const teamReturn = (serviceId: number | undefined): { to: string; state?: WorshipServiceRouteState } =>
  serviceId === undefined ? { to: '/teams-roles' } : { to: '/edit-worship-service', state: { id: serviceId, tab: 'teams' } }

/** The query of a services or templates grid from the table state. */
export const toWorshipQuery = (state: TableState): WorshipServiceQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The options of a lookup select. */
export const lookupOptions = (items: WorshipLookup[]) => items.map((item) => ({ value: idToText(item.id), label: item.name }))

/** The label of an item status id. */
export const itemStatusLabel = (statusId: number): string => WORSHIP_ITEM_STATUS_OPTIONS.find((option) => option.value === idToText(statusId))?.label ?? '-'

/** The label of a rehearsal status id. */
export const rehearsalStatusLabel = (statusId: number): string => REHEARSAL_STATUS_OPTIONS.find((option) => option.value === idToText(statusId))?.label ?? '-'

/** `7:00 AM - 8:30 AM`, or `-` when there is no time. */
export const timeRange = (startsAt: string | null, endsAt: string | null): string => {
  const start = formatClockTime(startsAt)
  const end = formatClockTime(endsAt)
  if (start === '' && end === '') return '-'
  return `${start || '-'} - ${end || '-'}`
}

/** The kind of day of the default times: the special panel when asked, else Sunday or a week day by the date. */
const dayKind = (isoDate: string, special: boolean): 'special' | 'sunday' | 'weekday' => {
  if (special) return 'special'
  const date = isoDatePart(isoDate)
  return date !== '' && isSunday(parseISO(date)) ? 'sunday' : 'weekday'
}

/** The default start and end (`HH:mm`, `''` when not set) of a service or a rehearsal on a date (P48). */
export const defaultTimes = (setting: WorshipSetting | undefined, isoDate: string, kind: 'mass' | 'rehearsal', special: boolean) => {
  if (!setting) return { startsAt: '', endsAt: '' }
  const day = dayKind(isoDate, special)
  const pick = {
    weekday: kind === 'mass' ? [setting.weekdayMassStartsAt, setting.weekdayMassEndsAt] : [setting.weekdayRehearsalStartsAt, setting.weekdayRehearsalEndsAt],
    sunday: kind === 'mass' ? [setting.sundayMassStartsAt, setting.sundayMassEndsAt] : [setting.sundayRehearsalStartsAt, setting.sundayRehearsalEndsAt],
    special: kind === 'mass' ? [setting.specialMassStartsAt, setting.specialMassEndsAt] : [setting.specialRehearsalStartsAt, setting.specialRehearsalEndsAt],
  }[day]
  return { startsAt: toInputTime(pick[0]), endsAt: toInputTime(pick[1]) }
}

/** True when the settings hold at least one time. */
export const hasDefaults = (setting: WorshipSetting | undefined): boolean => setting !== undefined && SETTING_KEYS.some((key) => setting[key] !== null)

//#region Services
/** A new service form. */
export const emptyWorshipService = (): WorshipServiceFormValues => ({ title: '', serviceDate: '', startsAt: '', endsAt: '', place: '', scheduleMemo: '', isTemplate: false })

/** Fills the form from the API row; a copy starts with an empty title and the template flag off. */
export const toWorshipServiceFormValues = (service: WorshipService, copy: boolean): WorshipServiceFormValues => ({
  title: copy ? '' : service.title,
  serviceDate: isoDatePart(service.serviceDate),
  startsAt: toInputTime(service.startsAt),
  endsAt: toInputTime(service.endsAt),
  place: service.place,
  scheduleMemo: service.scheduleMemo ?? '',
  isTemplate: copy ? false : service.isTemplate,
})

/** The shared JSON columns of an add, an update and a copy. */
export const toWorshipServiceInput = (v: WorshipServiceFormValues): WorshipServiceInput => ({
  title: v.title.trim(),
  serviceDate: v.serviceDate,
  startsAt: toApiTime(v.startsAt),
  endsAt: toApiTime(v.endsAt),
  place: v.place.trim(),
  scheduleMemo: emptyToUndefined(v.scheduleMemo),
})
//#endregion

//#region Settings
const SETTING_KEYS: (keyof WorshipDefaultTimes)[] = [
  'weekdayMassStartsAt', 'weekdayMassEndsAt', 'weekdayRehearsalStartsAt', 'weekdayRehearsalEndsAt',
  'sundayMassStartsAt', 'sundayMassEndsAt', 'sundayRehearsalStartsAt', 'sundayRehearsalEndsAt',
  'specialMassStartsAt', 'specialMassEndsAt', 'specialRehearsalStartsAt', 'specialRehearsalEndsAt',
]

/** Fills the settings form: the times as `HH:mm` or `''`, the office periods as form rows. */
export const toWorshipSettingFormValues = (setting: WorshipSetting | undefined): WorshipSettingFormValues => ({
  ...(Object.fromEntries(SETTING_KEYS.map((key) => [key, toInputTime(setting?.[key])])) as { [K in keyof WorshipDefaultTimes]: string }),
  officeTimings: (setting?.officeTimings ?? []).map((row) => ({ dayId: idToText(row.dayId), dayName: row.dayName, opensAt: toInputTime(row.opensAt), closesAt: toInputTime(row.closesAt) })),
})

/** The JSON body of the settings save: the times as `HH:mm:00` or null, the office periods by day and opening time. */
export const toWorshipSettingInput = (v: WorshipSettingFormValues): WorshipSettingInput => ({
  ...(Object.fromEntries(SETTING_KEYS.map((key) => [key, toApiTime(v[key]) || null])) as { [K in keyof WorshipDefaultTimes]: string | null }),
  officeTimings: sortOfficeTimingRows(v.officeTimings).map((row) => ({ dayId: Number(row.dayId), opensAt: toApiTime(row.opensAt), closesAt: toApiTime(row.closesAt) })),
})

/** The office periods by day, then by opening time (the order the API answers them). */
export const sortOfficeTimingRows = <T extends OfficeTimingFormRow>(rows: readonly T[]): T[] =>
  [...rows].sort((a, b) => Number(a.dayId) - Number(b.dayId) || a.opensAt.localeCompare(b.opensAt))

/** A new office period dialog. */
export const emptyOfficeTimingRow = (): OfficeTimingFormRow => ({ dayId: '', dayName: '', opensAt: '', closesAt: '' })
//#endregion

//#region Items and rehearsals
/** A new item dialog: the next order number, status Active. */
export const emptyWorshipItem = (nextOrderNo: number): WorshipItemFormValues => ({
  title: '', duration: '', orderNo: nextOrderNo > 999 ? '' : idToText(nextOrderNo), teamId: '', ledBy: '', statusId: '1', songIds: [],
})

/** Fills the item dialog from the API row. */
export const toWorshipItemFormValues = (item: WorshipItem): WorshipItemFormValues => ({
  title: item.title,
  duration: item.duration,
  orderNo: idToText(item.orderNo),
  teamId: idToText(item.teamId),
  ledBy: item.ledBy,
  statusId: idToText(item.statusId),
  songIds: item.songIds.map((id) => idToText(id)),
})

/** The JSON body of an item save. */
export const toWorshipItemInput = (serviceId: number, v: WorshipItemFormValues): WorshipItemInput => ({
  serviceId,
  title: v.title.trim(),
  duration: v.duration.trim(),
  orderNo: toPositiveInt(v.orderNo) ?? 0,
  teamId: toPositiveInt(v.teamId) ?? 0,
  ledBy: v.ledBy.trim(),
  statusId: toPositiveInt(v.statusId) ?? 0,
  songIds: v.songIds.map((id) => toPositiveInt(id)).filter((id): id is number => id !== undefined),
})

/** A new rehearsal dialog: status Not Started. */
export const emptyRehearsal = (): RehearsalFormValues => ({ title: '', itemId: '', rehearsalDate: '', startsAt: '', endsAt: '', statusId: '1', description: '' })

/** Fills the rehearsal dialog from the grid row. */
export const toRehearsalFormValues = (row: RehearsalRow): RehearsalFormValues => ({
  title: row.title,
  itemId: idToText(row.itemId),
  rehearsalDate: isoDatePart(row.rehearsalDate),
  startsAt: toInputTime(row.startsAt),
  endsAt: toInputTime(row.endsAt),
  statusId: idToText(row.statusId),
  description: row.description ?? '',
})

/** The JSON body of a rehearsal save. */
export const toRehearsalInput = (serviceId: number, v: RehearsalFormValues): RehearsalInput => ({
  serviceId,
  itemId: toPositiveInt(v.itemId) ?? 0,
  title: v.title.trim(),
  rehearsalDate: v.rehearsalDate,
  startsAt: emptyToUndefined(toApiTime(v.startsAt)),
  endsAt: emptyToUndefined(toApiTime(v.endsAt)),
  statusId: toPositiveInt(v.statusId) ?? 0,
  description: emptyToUndefined(v.description),
})
//#endregion

//#region Teams
/** A new team form. */
export const emptyWorshipTeam = (): WorshipTeamFormValues => ({ name: '', description: '', members: [] })

/** A new member row. */
export const emptyWorshipMember = (): WorshipMemberFormRow => ({ userId: '', userName: '', roleId: '', roleName: '', status: 'active' })

/** Fills the team form from the API row. */
export const toWorshipTeamFormValues = (team: WorshipTeam): WorshipTeamFormValues => ({
  name: team.name,
  description: team.description ?? '',
  members: team.members.map((member) => ({
    userId: idToText(member.userId),
    userName: member.userName,
    roleId: idToText(member.roleId),
    roleName: member.roleName,
    status: member.isActive ? 'active' : 'inactive',
  })),
})

/** The JSON body of a team save (the service of a service team, none for a parish team). */
export const toWorshipTeamInput = (serviceId: number | undefined, v: WorshipTeamFormValues): WorshipTeamBaseInput => ({
  serviceId,
  name: v.name.trim(),
  description: emptyToUndefined(v.description),
  members: v.members.map((member) => ({ userId: toPositiveInt(member.userId) ?? 0, roleId: toPositiveInt(member.roleId) ?? 0, isActive: member.status === 'active' })),
})
//#endregion