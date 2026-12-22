import type { TableState } from '@app/components/dataTable'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  Ministry, MinistryFormValues, MinistryInput, MinistryKind, MinistryMember, MinistryMemberFormValues, MinistryMemberInput, MinistryMemberQuery, MinistryMemberUpdateInput, MinistryQuery,
  MinistryTabKey, MinistryTabTarget,
  MinistryUpdateInput,
} from '../types/Ministry.types'
import { MINISTRY_MEMBER_STATUS } from '../validators/Ministry.validator'

/** The screens of one page of the module: the API controller, the routes, the menu route of the right, the titles, the button text and the id part of the controls. */
export interface MinistryKindConfig {
  controller: 'Council' | 'Association' | 'Community'
  listPath: string
  addPath: string
  editPath: string
  listTitle: string
  formTitle: string
  addLabel: string
  singular: string
  /** The PascalCase part of the control ids (`btnAddCouncil`, `tblCouncils`). */
  idPart: string
  exportName: string
}

/** The three pages (legacy "Council", "Groups And Associations", "Communities"); the list path is the menu route the right is read from (features 40, 42, 43). */
export const MINISTRY_KINDS: Readonly<Record<MinistryKind, MinistryKindConfig>> = Object.freeze({
  council: { controller: 'Council', listPath: '/councils', addPath: '/add-council', editPath: '/edit-council', listTitle: 'Councils', formTitle: 'Council Details', addLabel: 'Add Council', singular: 'Council', idPart: 'Council', exportName: 'councils' },
  association: { controller: 'Association', listPath: '/associations', addPath: '/add-association', editPath: '/edit-association', listTitle: 'Associations', formTitle: 'Association Details', addLabel: 'Add Association', singular: 'Association', idPart: 'Association', exportName: 'associations' },
  community: { controller: 'Community', listPath: '/communities', addPath: '/add-community', editPath: '/edit-community', listTitle: 'Communities', formTitle: 'Community Details', addLabel: 'Add Community', singular: 'Community', idPart: 'Community', exportName: 'communities' },
})

/** The page a route belongs to (every list, add and edit route of the module names exactly one kind). */
export const ministryKindFromPath = (pathname: string): MinistryKind => {
  const found = (Object.keys(MINISTRY_KINDS) as MinistryKind[]).find((kind) => {
    const config = MINISTRY_KINDS[kind]
    return [config.listPath, config.addPath, config.editPath].includes(pathname)
  })
  return found ?? 'council'
}

/** The id the edit screen received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const ministryIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The edit route of a ministry opened from Groups by one of its office bearers (P64): the id and the API kind number travel in `location.state`. */
export const GROUPS_EDIT_PATH = '/edit-my-ministry'

/** The Groups page the office bearer's form returns to. */
export const GROUPS_PATH = '/ministry-groups'

/** The API kind numbers of the three pages (1 association, 2 council, 4 community). */
const API_KINDS: Readonly<Partial<Record<number, MinistryKind>>> = Object.freeze({ 1: 'association', 2: 'council', 4: 'community' })

/** The ministry the Groups edit route received in `location.state` (`{ id, kind }`, the kind as the API number), or `undefined`. */
export const groupsEditFromState = (state: unknown): { id: number; kind: MinistryKind } | undefined => {
  const id = ministryIdFromState(state)
  if (id === undefined || typeof state !== 'object' || state === null || !('kind' in state) || typeof state.kind !== 'number') return undefined
  const kind = API_KINDS[state.kind]
  return kind === undefined ? undefined : { id, kind }
}

/** The query of the grid from the table state: the page, the sort and the search. */
export const toMinistryQuery = (state: TableState): MinistryQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of the members card from its table state and the ministry. */
export const toMinistryMemberQuery = (ministryId: number, state: TableState): MinistryMemberQuery => ({ ...toMinistryQuery(state), ministryId })

/** The status options of the member dialog (`MinistryMemberStatus`). */
export const MINISTRY_MEMBER_STATUS_OPTIONS = [
  { value: MINISTRY_MEMBER_STATUS.active, label: 'Active' },
  { value: MINISTRY_MEMBER_STATUS.inactive, label: 'Inactive' },
  { value: MINISTRY_MEMBER_STATUS.exit, label: 'Exit' },
] as const

/** The text of a member status. */
export const memberStatusText = (status: number): string => MINISTRY_MEMBER_STATUS_OPTIONS.find((option) => option.value === idToText(status))?.label ?? ''

/** The badge tone of a member status: active green, inactive grey, exit amber. */
export const memberStatusTone = (status: number): 'success' | 'neutral' | 'warning' => {
  const text = idToText(status)
  if (text === MINISTRY_MEMBER_STATUS.active) return 'success'
  return text === MINISTRY_MEMBER_STATUS.exit ? 'warning' : 'neutral'
}

/** A new form: nothing typed, active. */
export const emptyMinistry = (): MinistryFormValues => ({ name: '', establishedOn: '', isActive: true, vision: '', mission: '', description: '' })

/** Fills the edit form from the API row: a missing text is an empty field, the date `yyyy-MM-dd`. */
export const toMinistryFormValues = (ministry: Ministry): MinistryFormValues => ({
  name: ministry.name,
  establishedOn: isoDatePart(ministry.establishedOn),
  isActive: ministry.isActive,
  vision: ministry.vision ?? '',
  mission: ministry.mission ?? '',
  description: ministry.description ?? '',
})

/** The JSON body of an add: the trimmed texts (a blank optional one left out). */
export const toMinistryInput = (v: MinistryFormValues): MinistryInput => ({
  name: v.name.trim(),
  establishedOn: v.establishedOn,
  isActive: v.isActive,
  vision: emptyToUndefined(v.vision),
  mission: emptyToUndefined(v.mission),
  description: emptyToUndefined(v.description),
})

/** The JSON body of an update: the add body plus the id. */
export const toMinistryUpdateInput = (id: number, v: MinistryFormValues): MinistryUpdateInput => ({ ...toMinistryInput(v), id })

/** A new member dialog: a parish member, active, nothing else chosen. */
export const emptyMinistryMember = (): MinistryMemberFormValues => ({ personType: '10', personId: '', managementRoleId: '', dateFrom: '', dateTo: '', status: MINISTRY_MEMBER_STATUS.active })

/** Fills the edit dialog from the API row. */
export const toMinistryMemberFormValues = (member: MinistryMember): MinistryMemberFormValues => ({
  personType: idToText(member.personType),
  personId: idToText(member.personId),
  managementRoleId: idToText(member.managementRoleId),
  dateFrom: isoDatePart(member.dateFrom),
  dateTo: isoDatePart(member.dateTo),
  status: idToText(member.status),
})

/** The shared columns of an add and an update: the date of exit only with the Exit status (the API refuses it with another). */
const toMemberBase = (v: MinistryMemberFormValues) => ({
  personType: toPositiveInt(v.personType) ?? 0,
  personId: toPositiveInt(v.personId) ?? 0,
  managementRoleId: toPositiveInt(v.managementRoleId) ?? 0,
  dateFrom: v.dateFrom,
  dateTo: v.status === MINISTRY_MEMBER_STATUS.exit ? emptyToUndefined(v.dateTo) : undefined,
  status: toPositiveInt(v.status) ?? 0,
})

/** The JSON body of an add: the dialog values and the ministry of the form. */
export const toMinistryMemberInput = (ministryId: number, v: MinistryMemberFormValues): MinistryMemberInput => ({ ...toMemberBase(v), ministryId })

/** The JSON body of an update: the dialog values and the id (the ministry of the row never changes). */
export const toMinistryMemberUpdateInput = (id: number, v: MinistryMemberFormValues): MinistryMemberUpdateInput => ({ ...toMemberBase(v), id })

/** The tabs of an edited council, association or community, in their order (owner request 2026-12-22); each tab is its own route (F-22). */
export const MINISTRY_TABS: readonly { key: MinistryTabKey; id: string; label: string }[] = Object.freeze([
  { key: 'details', id: 'tabDetails', label: 'Details' },
  { key: 'meetings', id: 'tabMeetings', label: 'Meetings' },
  { key: 'activities', id: 'tabActivities', label: 'Activities' },
])

/** The route and state a tab of one ministry opens: Details the edit form, Meetings `/ministry-meetings`, Activities `/parent-activities`. */
export const ministryTabTarget = (kind: MinistryKind, id: number, key: MinistryTabKey): MinistryTabTarget => {
  if (key === 'meetings') return { path: '/ministry-meetings', state: { kind, ministryId: id } }
  if (key === 'activities') return { path: '/parent-activities', state: { kind, parentId: id } }
  return { path: MINISTRY_KINDS[kind].editPath, state: { id } }
}
