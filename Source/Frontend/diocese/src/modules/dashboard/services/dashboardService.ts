import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Dashboard, DashboardInstitutions, LegacyDashboardSchools } from '../types/Dashboard.types'

const route = (action: string) => apiPath('diocese', 'Dashboard', action)

/**
 * The dashboard of the signed-in user's diocese (Diocese API, `DashboardController`, feature 1): one read. The diocese, the user and the role come from the token, never from the
 * request. The method returns an `ApiResult` with the API's message (rule F-11).
 */
export const dashboardService = {
  /** The counts, the upcoming birthdays, the jubilees of the year, the Bishop's Message and the latest announcements the user may see. */
  get: async (): Promise<ApiResult<Dashboard>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Dashboard>>(route('GetDashboard'))),

  /** The diocese time zone, read from the Bishop's Message answer (null while none is configured); the dashboard shows the posted date in it. */
  bishopMessageZone: async (): Promise<ApiResult<{ timeZoneId: string | null }>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<{ timeZoneId: string | null }>>(apiPath('diocese', 'BishopMessage', 'GetMessage'))),

  /** The school figures of the legacy school system (legacy `Dashboard/GetDetails` through the forwarder; the diocese and the login come from the token). */
  schools: async (): Promise<ApiResult<LegacyDashboardSchools | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LegacyDashboardSchools | null>>(apiPath('diocese', 'Legacy/Dashboard', 'GetDetails'))),

  /** The counts of the Institutions card (`InstitutionReport/GetInstitutionReportSummary`, feature 74 Institution Report; the diocese comes from the token). */
  institutions: async (): Promise<ApiResult<DashboardInstitutions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DashboardInstitutions>>(apiPath('diocese', 'InstitutionReport', 'GetInstitutionReportSummary'))),
}
