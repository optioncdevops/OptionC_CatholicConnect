import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  AdminDashboard, DashboardCommitmentDeleteTarget, DashboardFailedDonationPage, DashboardFailedDonationQuery, DashboardNotifications, DashboardWishlistCount,
  DonorDashboard, SessionAnswer, SuperAdminDashboard,
} from '../types/Dashboard.types'

const route = (action: string) => apiPath('donor', 'Dashboard', action)

/**
 * The calls of the Donor dashboard (Donor API, `DashboardController`; the user, the organisation and the role come from the token). The
 * commitment delete, the failed donations and the wishlist count are the existing actions of phases 3 and 5, called here because a module never
 * imports another one. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const dashboardService = {
  /** The session read fresh from the database (`Authentication/GetSession`): an account or licence that ended answers 401 and the app signs out. */
  session: async (): Promise<ApiResult<SessionAnswer>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SessionAnswer>>(apiPath('donor', 'Authentication', 'GetSession'))),

  /** The Donor dashboard (role 3): the cards, the recent donations and commitments, the event invitations. */
  donor: async (): Promise<ApiResult<DonorDashboard>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DonorDashboard>>(route('GetDonorDashboard'))),

  /** The Admin dashboard (role 2) of the token's organisation. */
  admin: async (): Promise<ApiResult<AdminDashboard>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AdminDashboard>>(route('GetAdminDashboard'))),

  /** The Super Admin counters (role 1). */
  superAdmin: async (): Promise<ApiResult<SuperAdminDashboard>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SuperAdminDashboard>>(route('GetSuperAdminDashboard'))),

  /** The donor's open, unread group invitations (the header bell, role 3). */
  notifications: async (): Promise<ApiResult<DashboardNotifications>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DashboardNotifications>>(route('GetNotifications'))),

  /** Deletes one of the caller's commitments (`Commitment/DeleteMine`, owner checked): an item pledge or a money pledge. */
  deleteCommitment: async (target: DashboardCommitmentDeleteTarget): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(apiPath('donor', 'Commitment', 'DeleteMine'), { params: target })),

  /** One page of the caller's failed donations (`Giving/GetFailedDonations`): `listKind` 1 online, 2 in-hand checks. */
  failedDonations: async (query: DashboardFailedDonationQuery): Promise<ApiResult<DashboardFailedDonationPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DashboardFailedDonationPage>>(apiPath('donor', 'Giving', 'GetFailedDonations'), { params: query })),

  /** The number of events on the caller's wishlist (`Wishlist/GetCount`). */
  wishlistCount: async (): Promise<ApiResult<DashboardWishlistCount>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DashboardWishlistCount>>(apiPath('donor', 'Wishlist', 'GetCount'))),
}
