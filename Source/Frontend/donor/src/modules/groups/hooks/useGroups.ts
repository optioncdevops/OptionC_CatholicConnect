import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { groupService } from '../services/groupService'
import type { GroupCreateInput, GroupCreated, GroupInviteInput, GroupInviteResult, GroupMembersInput, GroupRespondInput, GroupUpdateInput } from '../types/Group.types'

/** Query keys of the group module: one place, so a mutation invalidates exactly what it changed. */
export const groupKeys = {
  all: ['groups'] as const,
  created: (query: PageQuery) => ['groups', 'created', query] as const,
  referred: (query: PageQuery) => ['groups', 'referred', query] as const,
  detail: (id: number) => ['groups', 'detail', id] as const,
  pending: (id: number) => ['groups', 'pending', id] as const,
  sharedEvents: (query: PageQuery) => ['groups', 'shared-events', query] as const,
  relationTypes: ['groups', 'lookups', 'relation-types'] as const,
}

const ONE_DAY_MS = 24 * 60 * 60_000

/** The Shared Events tab (paged on the server); only while the tab is open. */
export const useGroupSharedEvents = (query: PageQuery, enabled = true) =>
  useQuery({ queryKey: groupKeys.sharedEvents(query), queryFn: () => groupService.sharedEvents(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

export const useCreatedGroups = (query: PageQuery, enabled = true) =>
  useQuery({ queryKey: groupKeys.created(query), queryFn: () => groupService.created(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

export const useReferredGroups = (query: PageQuery, enabled = true) =>
  useQuery({ queryKey: groupKeys.referred(query), queryFn: () => groupService.referred(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

export const useGroup = (id: number | undefined) =>
  useQuery({ queryKey: groupKeys.detail(id ?? 0), queryFn: () => groupService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** The pending invitations; only a group admin may read them, so the page asks only when the donor administers the group. */
export const usePendingInvitations = (id: number | undefined, enabled: boolean) =>
  useQuery({ queryKey: groupKeys.pending(id ?? 0), queryFn: () => groupService.pendingInvitations(id ?? 0), select: (result) => result.data, enabled: Boolean(id) && enabled })

/** The relation types of the family group members: a list of two that never changes, fetched once and kept. */
export const useRelationTypes = () =>
  useQuery({ queryKey: groupKeys.relationTypes, queryFn: () => groupService.relationTypes(), select: (result) => result.data, staleTime: ONE_DAY_MS })

/** Every mutation of the module refetches the group queries it may have changed. */
function useGroupMutation<TInput, TResult>(mutationFn: (input: TInput) => Promise<ApiResult<TResult>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn, onSuccess: () => client.invalidateQueries({ queryKey: groupKeys.all }) })
}

export const useCreateGroup = () => useGroupMutation((input: GroupCreateInput): Promise<ApiResult<GroupCreated>> => groupService.create(input))
export const useUpdateGroup = () => useGroupMutation((input: GroupUpdateInput) => groupService.update(input))
export const useInviteGroupMembers = () => useGroupMutation((input: GroupInviteInput): Promise<ApiResult<GroupInviteResult>> => groupService.invite(input))
export const useUpdateGroupMembers = () => useGroupMutation((input: GroupMembersInput) => groupService.updateMembers(input))
export const useRespondToGroup = () => useGroupMutation((input: GroupRespondInput) => groupService.respond(input))
export const useExitGroup = () => useGroupMutation((groupId: number) => groupService.exit(groupId))
export const useMarkGroupRead = () => useGroupMutation((groupId: number) => groupService.markRead(groupId))
export const useDeleteGroup = () => useGroupMutation((groupId: number) => groupService.remove(groupId))
export const useRemoveGroupMember = () => useGroupMutation(({ groupId, memberId }: { groupId: number; memberId: number }) => groupService.removeMember(groupId, memberId))
export const useDeletePendingInvitation = () =>
  useGroupMutation(({ groupId, invitationId }: { groupId: number; invitationId: number }) => groupService.deletePendingInvitation(groupId, invitationId))
