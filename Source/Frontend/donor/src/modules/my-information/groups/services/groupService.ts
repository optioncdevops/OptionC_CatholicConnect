import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  GroupCreateInput, GroupCreated, GroupSharedEvent, GroupDetail, GroupInvitation, GroupInviteInput, GroupInviteResult, GroupMembersInput, GroupRespondInput, GroupSummary,
  GroupUpdateInput, RelationType,
} from '../types/Group.types'

const route = (action: string) => apiPath('donor', 'Group', action)
const lookupRoute = (action: string) => apiPath('donor', 'Lookup', action)
const shareRoute = (action: string) => apiPath('donor', 'EventShare', action)

/**
 * The signed-in donor's groups (Donor API, `GroupController`, Donor only; the caller is the token's user). Lists are paged, sorted (`name`,
 * `created`) and searched on the server (rule F-14), ids travel in the query string of GET and DELETE. Every method returns an `ApiResult`
 * with the API's message (rule F-11). A change to a group the donor does not administer answers 403, a group he does not belong to 404.
 */
export const groupService = {
  created: async (query: PageQuery): Promise<ApiResult<PagedResult<GroupSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<GroupSummary>>>(route('GetCreated'), { params: query })),

  referred: async (query: PageQuery): Promise<ApiResult<PagedResult<GroupSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<GroupSummary>>>(route('GetReferred'), { params: query })),

  get: async (groupId: number): Promise<ApiResult<GroupDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<GroupDetail>>(route('GetById'), { params: { groupId } })),

  pendingInvitations: async (groupId: number): Promise<ApiResult<GroupInvitation[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<GroupInvitation[]>>(route('GetPendingInvitations'), { params: { groupId } })),

  create: async (input: GroupCreateInput): Promise<ApiResult<GroupCreated>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<GroupCreated>>(route('Create'), input)),

  /** Invites e-mails; an e-mail without an account waits as a pending invitation and is linked when it signs up (no mail is sent). */
  invite: async (input: GroupInviteInput): Promise<ApiResult<GroupInviteResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<GroupInviteResult>>(route('Invite'), input)),

  update: async (input: GroupUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('Update'), input)),

  updateMembers: async (input: GroupMembersInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateMembers'), input)),

  /** Joins (accept) or rejects the signed-in donor's own invitation. */
  respond: async (input: GroupRespondInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('Respond'), input)),

  exit: async (groupId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('Exit'), { groupId })),

  /** Marks the signed-in donor's own invitation as read (legacy UpdateReadInvitation). */
  markRead: async (groupId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('MarkRead'), { groupId })),

  remove: async (groupId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('Delete'), { params: { groupId } })),

  removeMember: async (groupId: number, memberId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('RemoveMember'), { params: { groupId, memberId } })),

  deletePendingInvitation: async (groupId: number, invitationId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeletePendingInvitation'), { params: { groupId, invitationId } })),

  /** The relation types of family group members (Mother, Father). */
  relationTypes: async (): Promise<ApiResult<RelationType[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<RelationType[]>>(lookupRoute('GetRelationTypes'))),

  /** Shared Events: the events shared in the caller's joined groups (`sortBy` `shared` / `event` / `group`). */
  sharedEvents: async (query: PageQuery): Promise<ApiResult<PagedResult<GroupSharedEvent>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<GroupSharedEvent>>>(shareRoute('GetGroupSharedEvents'), { params: query })),
}
