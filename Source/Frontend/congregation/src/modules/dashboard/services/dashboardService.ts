import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { PortalDashboard, PortalInstitutions } from '../types/Dashboard.types'

/** The dashboard of the Congregation portal (Congregation API, `Dashboard`, README 10.2): the counts of the token's scope. */
export const dashboardService = {
  get: async (): Promise<ApiResult<PortalDashboard>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PortalDashboard>>(apiPath('congregation', 'Dashboard', 'GetDashboard'))),

  /** The counts of the Institutions tiles (`InstitutionReport/GetInstitutionReportSummary`, the right of menu 8 Institutions, Provincial only). */
  institutions: async (): Promise<ApiResult<PortalInstitutions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PortalInstitutions>>(apiPath('congregation', 'InstitutionReport', 'GetInstitutionReportSummary'))),
}
