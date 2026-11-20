import type { TableState } from '@app/components/dataTable'
import { isoDatePart, todayIsoDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { Ministry, MinistryFormValues, MinistryInput, MinistryMemberRow, MinistryPersonOption, MinistryRoleOption } from '../types/Ministry.types'
import { MINISTRY_MEMBER_STATUS } from '../validators/Ministry.validator'

/** The four bodies of the module. One backend table pair serves them all; the controller (and the feature right) tells them apart. */
export type MinistryKindKey = 'council' | 'commission' | 'association' | 'community'

/** Everything that differs between the four bodies: the API controller and its action names, the routes, and the wording of the screens. */
export interface MinistryKindConfig {
  key: MinistryKindKey
  /** The Diocese API controller (`Council`, `Commission`, `Association`, `Community`). */
  controller: string
  /** The action names of that controller (`ApiActionName.Diocese`). */
  actions: { list: string; get: string; options: string; save: string; update: string; remove: string }
  /** The routes (rule F-22): the list, and the add and edit form (the id travels in `location.state`). The list route is also the menu route that carries the feature right. */
  paths: { list: string; add: string; edit: string }
  /** The page title and toast title ("Council Details"). */
  title: string
  /** The singular label used in field names and messages ("Council"). */
  label: string
  /** The same word for running text ("council"): a placeholder or a hint. */
  noun: string
  addLabel: string
  searchPlaceholder: string
  exportFileName: string
  emptyTitle: string
  emptyDescription: string
  /** Only associations have the two settings (allow priests and nuns, allow staff) and the process tab. */
  isAssociation: boolean
}

/** The four kinds in the order of the menu (Council, Commissions, Associations, Communities). */
export const MINISTRY_KINDS: readonly MinistryKindConfig[] = Object.freeze([
  {
    key: 'council',
    controller: 'Council',
    actions: { list: 'GetCouncils', get: 'GetCouncil', options: 'GetCouncilOptions', save: 'SaveCouncil', update: 'UpdateCouncil', remove: 'DeleteCouncil' },
    paths: { list: '/councils', add: '/add-council', edit: '/edit-council' },
    title: 'Council Details',
    label: 'Council',
    noun: 'council',
    addLabel: 'Add Council',
    searchPlaceholder: 'Search by name...',
    exportFileName: 'council-details',
    emptyTitle: 'No Councils Found',
    emptyDescription: 'the first council',
    isAssociation: false,
  },
  {
    key: 'commission',
    controller: 'Commission',
    actions: { list: 'GetCommissions', get: 'GetCommission', options: 'GetCommissionOptions', save: 'SaveCommission', update: 'UpdateCommission', remove: 'DeleteCommission' },
    paths: { list: '/commissions', add: '/add-commission', edit: '/edit-commission' },
    title: 'Commission Details',
    label: 'Commission',
    noun: 'commission',
    addLabel: 'Add Commission',
    searchPlaceholder: 'Search by name...',
    exportFileName: 'commission-details',
    emptyTitle: 'No Commissions Found',
    emptyDescription: 'the first commission',
    isAssociation: false,
  },
  {
    key: 'association',
    controller: 'Association',
    actions: { list: 'GetAssociations', get: 'GetAssociation', options: 'GetAssociationOptions', save: 'SaveAssociation', update: 'UpdateAssociation', remove: 'DeleteAssociation' },
    paths: { list: '/associations', add: '/add-association', edit: '/edit-association' },
    title: 'Association Details',
    label: 'Association',
    noun: 'association',
    addLabel: 'Add Association',
    searchPlaceholder: 'Search by name...',
    exportFileName: 'association-details',
    emptyTitle: 'No Associations Found',
    emptyDescription: 'the first association',
    isAssociation: true,
  },
  {
    key: 'community',
    controller: 'Community',
    actions: { list: 'GetCommunities', get: 'GetCommunity', options: 'GetCommunityOptions', save: 'SaveCommunity', update: 'UpdateCommunity', remove: 'DeleteCommunity' },
    paths: { list: '/communities', add: '/add-community', edit: '/edit-community' },
    title: 'Community Details',
    label: 'Community',
    noun: 'community',
    addLabel: 'Add Community',
    searchPlaceholder: 'Search by name...',
    exportFileName: 'community-details',
    emptyTitle: 'No Communities Found',
    emptyDescription: 'the first community',
    isAssociation: false,
  },
] as const)

/** The kind whose list, add or edit route is `pathname`, or `undefined` for any other path. */
export const ministryKindFromPath = (pathname: string): MinistryKindConfig | undefined =>
  MINISTRY_KINDS.find((kind) => kind.paths.list === pathname || kind.paths.add === pathname || kind.paths.edit === pathname)

/** The id an edit screen received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const ministryIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The tabs of a ministry form: the members, the association's process, and the Activities and Minutes Of Meeting of phase 6. */
export type MinistryTabKey = 'members' | 'processes' | 'activities' | 'meetings'

/** The tab a ministry edit screen should open on, from `location.state` (`{ id, tab }`: the activity and meeting screens return with the tab they came from); `undefined` when none is given. */
export const ministryTabFromState = (state: unknown): MinistryTabKey | undefined => {
  if (typeof state !== 'object' || state === null || !('tab' in state)) return undefined
  return state.tab === 'members' || state.tab === 'processes' || state.tab === 'activities' || state.tab === 'meetings' ? state.tab : undefined
}

/** The list query of a ministry grid from the table state: the page, the sort and the search. */
export const toMinistryQuery = (state: TableState) => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The status of a body or a process, as the Status column and select show it. */
export const MINISTRY_STATUS_OPTIONS = Object.freeze([{ value: '1', label: 'Active' }, { value: '0', label: 'Inactive' }] as const)

/** The status of a member, as the member dialog's Status select offers it. */
export const MINISTRY_MEMBER_STATUS_OPTIONS = Object.freeze([{ value: '1', label: 'Active' }, { value: '2', label: 'Inactive' }, { value: '3', label: 'Exit' }] as const)

/** The text of the Status column of a body or process. */
export const statusLabel = (isActive: boolean): string => (isActive ? 'Active' : 'Inactive')

/** The text of the Status column of a member for the API code (`''` for a code the dialog does not know). */
export const memberStatusLabel = (status: string | number): string => MINISTRY_MEMBER_STATUS_OPTIONS.find((option) => option.value === String(status))?.label ?? ''

/** A new form starts empty and Active, established today, with both association settings on (the server default). */
export const emptyMinistry = (): MinistryFormValues => ({
  name: '', establishedOn: todayIsoDate(), isActive: '1', vision: '', mission: '', description: '', allowPriestNun: true, allowStaff: true, members: [],
})

/** The key of a member row from the API: its stored id, so it stays the same across saves. */
const storedKey = (id: number): string => `m${String(id)}`

/** The key of the next new member row: rows from the API keep `m{id}`, new rows are numbered `n1`, `n2`, ... after the highest new one. */
export const nextMemberKey = (rows: readonly { key: string }[]): string =>
  `n${String(rows.reduce((highest, row) => (row.key.startsWith('n') ? Math.max(highest, toPositiveInt(row.key.slice(1)) ?? 0) : highest), 0) + 1)}`

/** Fills the edit form from the API record: the ids become the text of the selects, the dates `yyyy-MM-dd`, a missing text an empty field. */
export const toFormValues = (ministry: Ministry): MinistryFormValues => ({
  name: ministry.name,
  establishedOn: isoDatePart(ministry.establishedOn),
  isActive: ministry.isActive ? '1' : '0',
  vision: ministry.vision ?? '',
  mission: ministry.mission ?? '',
  description: ministry.description ?? '',
  allowPriestNun: ministry.allowPriestNun,
  allowStaff: ministry.allowStaff,
  members: ministry.members.map((member): MinistryMemberRow => ({
    key: storedKey(member.id),
    id: idToText(member.id),
    userId: idToText(member.userId),
    personName: member.personName,
    managementRoleId: idToText(member.managementRoleId),
    managementRoleName: member.managementRoleName,
    dateFrom: isoDatePart(member.dateFrom),
    dateTo: isoDatePart(member.dateTo),
    status: String(member.status),
  })),
})

/**
 * The body of an add or update call. The exit date is sent only with the Exit status; a row that has a stored id keeps it (the server keeps that member and its history), a new
 * row has none. The two association settings are sent as they are for an association and as `true` for every other kind (the server ignores them there).
 */
export const toInput = (values: MinistryFormValues, isAssociation: boolean): MinistryInput => ({
  name: values.name.trim(),
  establishedOn: values.establishedOn,
  isActive: values.isActive === '1',
  vision: emptyToUndefined(values.vision) ?? null,
  mission: emptyToUndefined(values.mission) ?? null,
  description: emptyToUndefined(values.description) ?? null,
  allowPriestNun: isAssociation ? values.allowPriestNun : true,
  allowStaff: isAssociation ? values.allowStaff : true,
  members: values.members.map((member) => ({
    ...(toPositiveInt(member.id) ? { id: toPositiveInt(member.id) } : {}),
    userId: toPositiveInt(member.userId) ?? 0,
    managementRoleId: toPositiveInt(member.managementRoleId) ?? 0,
    dateFrom: member.dateFrom,
    dateTo: member.status === MINISTRY_MEMBER_STATUS.exit ? emptyToUndefined(member.dateTo) ?? null : null,
    status: toPositiveInt(member.status) ?? 0,
  })),
})

/** The roles of the member dialog as select options. */
export const toRoleOptions = (roles: readonly MinistryRoleOption[]) => roles.map((role) => ({ value: idToText(role.id), label: role.name }))

/** The people of the member dialog as select options ("Name (Group)"); the person already chosen is kept in the list even when the typed search no longer finds them. */
export const toPersonOptions = (people: readonly MinistryPersonOption[], chosen?: { userId: string; personName: string }) => {
  const options = people.map((person) => ({ value: idToText(person.id), label: person.personGroup ? `${person.name} (${person.personGroup})` : person.name }))
  return chosen && chosen.userId !== '' && !options.some((option) => option.value === chosen.userId) ? [{ value: chosen.userId, label: chosen.personName }, ...options] : options
}

/** The API's number of each kind (`MinistryKind` of the Diocese API: 1 association, 2 council, 3 commission, 4 community). */
export const MINISTRY_KIND_NUMBERS: Readonly<Record<MinistryKindKey, number>> = Object.freeze({ association: 1, council: 2, commission: 3, community: 4 })

/** The kind with the API number, or `undefined` for a number the table does not know. */
export const ministryKindFromNumber = (value: number): MinistryKindConfig | undefined => MINISTRY_KINDS.find((kind) => MINISTRY_KIND_NUMBERS[kind.key] === value)

/** The "Ministries" page (menu "Ministries" > "Ministries", feature 50): every body of the diocese in one list. */
export const MINISTRY_OVERVIEW_PATH = '/ministries'

/** The page title of the "Ministries" page. */
export const MINISTRY_OVERVIEW_TITLE = 'Ministries'

/** The kind filter of the "Ministries" page: the four kinds in menu order. */
export const MINISTRY_KIND_OPTIONS = MINISTRY_KINDS.map((kind) => ({ value: String(MINISTRY_KIND_NUMBERS[kind.key]), label: kind.label }))

/** The query of the "Ministries" page from the table state and the chosen kind (`null` for every kind). */
export const toMinistryOverviewQuery = (state: TableState, kind: string | null) => ({ ...toMinistryQuery(state), kind: toPositiveInt(kind) })
