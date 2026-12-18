import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Dashboard, DashboardInstitutions, ParishClock } from '../types/Dashboard.types'

const route = (action: string) => apiPath('parish', 'Dashboard', action)

/**
 * Dashboard (Parish API, `DashboardController`, feature 1): the parish header, the figures and sections the role may read (decision P76) and the banners. The
 * parish is never sent. Returns an `ApiResult` with the API's message (rule F-11); a banner is the image itself.
 */
export const dashboardService = {
  get: async (): Promise<ApiResult<Dashboard>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Dashboard>>(route('GetDashboard'))),

  /** The server's time and the parish's time zone (`Dashboard/GetParishClock`). */
  clock: async (): Promise<ApiResult<ParishClock>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ParishClock>>(route('GetParishClock'))),

  /** A banner as an image (it needs the bearer token, so an `<img src>` cannot fetch it); a banner of another parish is a 404. */
  banner: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetDashboardBanner'), { params: { id }, responseType: 'blob' }),

  /** The counts of the Institutions card (`InstitutionReport/GetInstitutionReportSummary`, feature 128 Institution Report; the parish comes from the token). */
  institutions: async (): Promise<ApiResult<DashboardInstitutions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DashboardInstitutions>>(apiPath('parish', 'InstitutionReport', 'GetInstitutionReportSummary'))),
}
