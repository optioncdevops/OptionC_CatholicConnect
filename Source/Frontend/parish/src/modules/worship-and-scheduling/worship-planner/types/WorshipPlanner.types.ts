import type { PageQuery } from '@app/api/unwrapEnvelope'

/** An id and a name of a lookup list (`LookupResult`). */
export interface WorshipLookup {
  id: number
  name: string
}

/** One row of the services or templates grid (`WorshipServiceListResult`); the times are `HH:mm:ss`. */
export interface WorshipServiceRow {
  id: number
  title: string
  serviceDate: string
  startsAt: string
  endsAt: string
  place: string
  isTemplate: boolean
  templatedAt: string | null
}

/** One service of the form (`WorshipServiceResult`). */
export interface WorshipService extends WorshipServiceRow {
  scheduleMemo: string | null
}

/** One office period of the parish (`OfficeTimingResult`, script 887): the week day (1 Monday to 7 Sunday) with its name, the times as `HH:mm:ss`. */
export interface OfficeTiming {
  dayId: number
  dayName: string
  opensAt: string
  closesAt: string
}

/** The twelve default times of the parish, each `HH:mm:ss` or null. */
export interface WorshipDefaultTimes {
  weekdayMassStartsAt: string | null
  weekdayMassEndsAt: string | null
  weekdayRehearsalStartsAt: string | null
  weekdayRehearsalEndsAt: string | null
  sundayMassStartsAt: string | null
  sundayMassEndsAt: string | null
  sundayRehearsalStartsAt: string | null
  sundayRehearsalEndsAt: string | null
  specialMassStartsAt: string | null
  specialMassEndsAt: string | null
  specialRehearsalStartsAt: string | null
  specialRehearsalEndsAt: string | null
}

/** The worship settings of the parish (`WorshipSettingResult`): the twelve default times and the office periods by day and time. */
export interface WorshipSetting extends WorshipDefaultTimes {
  officeTimings: OfficeTiming[]
}

/** The query of the services and templates grids. */
export type WorshipServiceQuery = PageQuery

/** How Worship Services shows the services: a grid of cards (the default) or the table. */
export type WorshipServiceListView = 'cards' | 'table'

/** One order the card view offers: the key of its select option, its label and the table sort it sets (`serviceDate` or `title`, the keys the API whitelists). */
export interface WorshipServiceCardSort {
  value: string
  label: string
  sorting: { id: string; desc: boolean }
}

/** What the service form received in `location.state`: the service to edit, or the service or template to copy, and the tab to open. */
export interface WorshipServiceRouteState {
  id?: number
  sourceId?: number
  tab?: WorshipServiceTab
}

/** The tabs of a saved service. */
export type WorshipServiceTab = 'details' | 'teams' | 'schedules' | 'rehearsals'

/** The values of the service form (the date `yyyy-MM-dd`, the times `HH:mm`). */
export interface WorshipServiceFormValues {
  title: string
  serviceDate: string
  startsAt: string
  endsAt: string
  place: string
  scheduleMemo: string
  isTemplate: boolean
}

/** The shared columns of a service save (`WorshipServiceBaseDTO`); the times are `HH:mm:00`. */
export interface WorshipServiceInput {
  title: string
  serviceDate: string
  startsAt: string
  endsAt: string
  place: string
  scheduleMemo?: string
}

/** The JSON body of `UpdateWorshipService`. */
export interface WorshipServiceUpdateInput extends WorshipServiceInput {
  id: number
  isTemplate: boolean
}

/** The JSON body of `CloneWorshipService`. */
export interface WorshipServiceCloneInput extends WorshipServiceInput {
  sourceId: number
}

/** One office period of the settings form: the day id as text, the times as `HH:mm`, the day name for the grid. */
export interface OfficeTimingFormRow {
  dayId: string
  dayName: string
  opensAt: string
  closesAt: string
}

/** The values of the settings form: the twelve times as `HH:mm` or `''`, and the office periods. */
export type WorshipSettingFormValues = { [K in keyof WorshipDefaultTimes]: string } & { officeTimings: OfficeTimingFormRow[] }

/** One office period of `SaveWorshipSetting` (`OfficeTimingDTO`): the day, the times as `HH:mm:00`. */
export interface OfficeTimingInput {
  dayId: number
  opensAt: string
  closesAt: string
}

/** The JSON body of `SaveWorshipSetting`: the twelve times as `HH:mm:00` or null, and the office periods (replaced by the save). */
export type WorshipSettingInput = { [K in keyof WorshipDefaultTimes]: string | null } & { officeTimings: OfficeTimingInput[] }

/** One schedule item of a service (`WorshipServiceItemListResult`). */
export interface WorshipItemRow {
  id: number
  title: string
  duration: string
  orderNo: number
  teamId: number
  teamName: string
  ledBy: string
  statusId: number
  songs: string | null
}

/** One schedule item of the dialog (`WorshipServiceItemResult`). */
export interface WorshipItem {
  id: number
  serviceId: number
  title: string
  duration: string
  orderNo: number
  teamId: number
  ledBy: string
  statusId: number
  songIds: number[]
}

/** The lists of the item dialog: the teams of the service and the songs of the parish. */
export interface WorshipItemOptions {
  teams: WorshipLookup[]
  songs: WorshipLookup[]
}

/** The values of the item dialog. */
export interface WorshipItemFormValues {
  title: string
  duration: string
  orderNo: string
  teamId: string
  ledBy: string
  statusId: string
  songIds: string[]
}

/** The shared columns of an item save. */
export interface WorshipItemBaseInput {
  title: string
  duration: string
  orderNo: number
  teamId: number
  ledBy: string
  statusId: number
  songIds: number[]
}

/** The JSON body of `SaveWorshipServiceItem`. */
export interface WorshipItemInput extends WorshipItemBaseInput {
  serviceId: number
}

/** The JSON body of `UpdateWorshipServiceItem`. */
export interface WorshipItemUpdateInput extends WorshipItemBaseInput {
  id: number
}

/** One rehearsal of a service (`RehearsalListResult`). */
export interface RehearsalRow {
  id: number
  itemId: number
  itemTitle: string
  title: string
  rehearsalDate: string
  startsAt: string | null
  endsAt: string | null
  statusId: number
  description: string | null
}

/** One schedule item of the rehearsal dialog (`WorshipItemOptionResult`). */
export interface WorshipItemOption {
  id: number
  orderNo: number
  title: string
}

/** The values of the rehearsal dialog. */
export interface RehearsalFormValues {
  title: string
  itemId: string
  rehearsalDate: string
  startsAt: string
  endsAt: string
  statusId: string
  description: string
}

/** The shared columns of a rehearsal save. */
export interface RehearsalBaseInput {
  itemId: number
  title: string
  rehearsalDate: string
  startsAt?: string
  endsAt?: string
  statusId: number
  description?: string
}

/** The JSON body of `SaveRehearsal`. */
export interface RehearsalInput extends RehearsalBaseInput {
  serviceId: number
}

/** The JSON body of `UpdateRehearsal`. */
export interface RehearsalUpdateInput extends RehearsalBaseInput {
  id: number
}

/** One team of the grid (`WorshipTeamListResult`). */
export interface WorshipTeamRow {
  id: number
  name: string
  description: string | null
  activeCount: number
  inactiveCount: number
}

/** One member of a team (`WorshipTeamMemberResult`). */
export interface WorshipTeamMember {
  userId: number
  userName: string
  roleId: number
  roleName: string
  isActive: boolean
}

/** One team of the form (`WorshipTeamResult`). */
export interface WorshipTeam {
  id: number
  serviceId: number | null
  name: string
  description: string | null
  members: WorshipTeamMember[]
}

/** The lists of the team form: the worship roles and the sign-in roles of the parish users (the member filter). */
export interface WorshipTeamOptions {
  roles: WorshipLookup[]
  loginRoles: WorshipLookup[]
}

/** What the team form received in `location.state`: the service of a service team (none for a parish team) and the team to edit. */
export interface WorshipTeamRouteState {
  serviceId?: number
  id?: number
}

/** One member row of the team form (the ids as text, with their names). */
export interface WorshipMemberFormRow {
  userId: string
  userName: string
  roleId: string
  roleName: string
  status: string
}

/** The values of the team form. */
export interface WorshipTeamFormValues {
  name: string
  description: string
  members: WorshipMemberFormRow[]
}

/** The values of the member dialog (the sign-in role filter is not saved). */
export interface WorshipMemberDialogValues extends WorshipMemberFormRow {
  loginRoleId: string
}

/** The shared columns of a team save. */
export interface WorshipTeamBaseInput {
  serviceId?: number
  name: string
  description?: string
  members: { userId: number; roleId: number; isActive: boolean }[]
}

/** The JSON body of `UpdateWorshipTeam`. */
export interface WorshipTeamUpdateInput extends WorshipTeamBaseInput {
  id: number
}

/** One worship role with its usage (`WorshipRoleResult`). */
export interface WorshipRole extends WorshipLookup {
  inUse: boolean
}

/** The value of the role dialog. */
export interface WorshipRoleFormValues {
  name: string
}