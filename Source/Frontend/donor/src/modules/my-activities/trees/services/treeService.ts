import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { EventTree, TreeEvent, TreeKind } from '../types/Tree.types'

const route = (action: string) => apiPath('donor', 'EventTree', action)

/** The action names of each tree: its event picker and its tree. */
const ACTIONS: Record<TreeKind, { events: string; tree: string }> = {
  invited: { events: 'GetInvitedEvents', tree: 'GetInvitedTree' },
  giving: { events: 'GetGivingTreeEvents', tree: 'GetGivingTree' },
}

/**
 * The referral trees (Donor API, `EventTreeController`): the Invited Tree of the signed-in donor (Donor) and the Giving Tree of the Admin's
 * organisation (Admin). The pickers are bounded by the caller's organisations and returned whole; a tree is a flat list of people with their
 * parent, up to 5 levels. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const treeService = {
  events: async (kind: TreeKind): Promise<ApiResult<TreeEvent[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<TreeEvent[]>>(route(ACTIONS[kind].events))),

  tree: async (kind: TreeKind, eventId: number): Promise<ApiResult<EventTree>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EventTree>>(route(ACTIONS[kind].tree), { params: { eventId } })),
}
