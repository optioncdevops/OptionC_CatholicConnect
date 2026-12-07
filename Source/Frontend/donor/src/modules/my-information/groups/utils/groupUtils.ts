import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/formControls'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  GroupCreateInput, GroupDetail, GroupFormValues, GroupMember, GroupMemberUpdate, GroupRouteState, GroupSummary, GroupUpdateInput, RelationType,
} from '../types/Group.types'
import { GROUP_TYPES } from '../validators/Group.validator'

/** The paths of the group screens (the menu path `/groups`, add and edit; the id of an edit travels in `location.state`, rule F-22). */
export const GROUP_PATHS = Object.freeze({
  list: '/groups',
  add: '/groups/add',
  edit: '/groups/edit',
  /** The event details of a shared event (`{ eventId }` in `location.state`). */
  eventDetails: '/event-details',
} as const)

/** The member statuses of `Donor.DonorGroupMembers.StatusId`. */
export const GROUP_STATUS = Object.freeze({ invited: 1, joined: 2 } as const)

/** The Group Type choices of Add Group (legacy: Family Group is the default). */
export const GROUP_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: GROUP_TYPES.family, label: 'Family Group' },
  { value: GROUP_TYPES.friends, label: 'Friends Group' },
])

/** The label of a group type. */
export const groupTypeLabel = (isFamilyGroup: boolean): string => (isFamilyGroup ? 'Family Group' : 'Friends Group')

/** The paged query of a server-bound table (rule F-14). */
export const toPageQuery = (state: TableState): PageQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: state.search || undefined,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The group an edit was opened for, from `location.state`; `undefined` when the state is missing or holds no id. */
export const groupIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  const { id } = state as GroupRouteState
  return typeof id === 'number' && id > 0 ? id : undefined
}

/** The legacy row rules of the group lists (the server enforces them again). */
export const isInvitation = (row: GroupSummary): boolean => row.myStatusId === GROUP_STATUS.invited
export const canEditGroup = (row: GroupSummary): boolean => row.myStatusId === GROUP_STATUS.joined && row.isGroupAdmin
export const canDeleteGroup = (row: GroupSummary): boolean => row.myStatusId === GROUP_STATUS.joined && (row.isCreator || row.isGroupAdmin)
export const canExitGroup = (row: GroupSummary): boolean => row.myStatusId === GROUP_STATUS.joined

/** The members the edit form lists (legacy: invited and joined), and whether a row may be removed (not the creator, not oneself). */
export const isActiveMember = (member: GroupMember): boolean => member.statusId === GROUP_STATUS.invited || member.statusId === GROUP_STATUS.joined
export const canRemoveMember = (member: GroupMember, myMemberId: number): boolean => !member.isCreator && member.memberId !== myMemberId

/** The Relation Type select: the id as text. */
export const relationOptions = (items: readonly RelationType[]): Option[] => items.map((item) => ({ value: idToText(item.id), label: item.name }))

/** A new form: a family group (legacy default). */
export const emptyGroup = (): GroupFormValues => ({ groupType: GROUP_TYPES.family, groupName: '', purpose: '' })

/** Fills the form from the API record. */
export const toFormValues = (group: GroupDetail): GroupFormValues => ({
  groupType: group.isFamilyGroup ? GROUP_TYPES.family : GROUP_TYPES.friends,
  groupName: group.groupName,
  purpose: group.purpose,
})

/** The body of an add. */
export const toCreateInput = (values: GroupFormValues): GroupCreateInput => ({
  groupName: values.groupName.trim(),
  purpose: values.purpose.trim(),
  isFamilyGroup: values.groupType === GROUP_TYPES.family,
})

/** The body of an update (the type does not change). */
export const toUpdateInput = (groupId: number, values: GroupFormValues): GroupUpdateInput => ({
  groupId,
  groupName: values.groupName.trim(),
  purpose: values.purpose.trim(),
})

/** The changed member rows as the body items (one per member). */
export const toMemberUpdates = (changes: Readonly<Record<number, GroupMemberUpdate>>): GroupMemberUpdate[] => Object.values(changes)

/** The relation type of a select value (empty = none). */
export const relationFromText = (text: string): number | null => toPositiveInt(text) ?? null
