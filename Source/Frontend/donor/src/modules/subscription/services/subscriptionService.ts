import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { GroupSubscriptionInput, OrganizationSubscriptionInput, SubscriptionHistory, SubscriptionList } from '../types/Subscription.types'

const route = (action: string) => apiPath('donor', 'Subscription', action)

/**
 * The signed-in donor's subscriptions (Donor API, `SubscriptionController`, Donor only; the donor is the token's user): his organisations and
 * joined groups (a bounded list, returned whole), their history, the organisation logos and Subscribe / Unsubscribe (the value sent is the new
 * value). Every method returns an `ApiResult` with the API's message (rule F-11), except the logo, which is the image file itself.
 */
export const subscriptionService = {
  list: async (): Promise<ApiResult<SubscriptionList>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SubscriptionList>>(route('GetList'))),

  organizationHistory: async (organizationId: number): Promise<ApiResult<SubscriptionHistory>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SubscriptionHistory>>(route('GetOrganizationHistory'), { params: { organizationId } })),

  groupHistory: async (groupId: number): Promise<ApiResult<SubscriptionHistory>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SubscriptionHistory>>(route('GetGroupHistory'), { params: { groupId } })),

  /** An organisation's logo as an image (it needs the bearer token, so an `<img src>` cannot fetch it); no logo is a 404. */
  logo: async (organizationId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetLogo'), { params: { organizationId }, responseType: 'blob', skipRetry: true }),

  setOrganization: async (input: OrganizationSubscriptionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetOrganization'), input)),

  setGroup: async (input: GroupSubscriptionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetGroup'), input)),
}
