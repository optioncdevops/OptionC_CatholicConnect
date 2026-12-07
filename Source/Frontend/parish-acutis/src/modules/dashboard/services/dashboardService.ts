import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { DashboardSummary, InstitutionSummary } from '../types/Dashboard.types'

const route = (action: string) => apiPath('parishAcutis', 'Dashboard', action)

/**
 * The dashboard of the Acutis portal (ParishAcutis API): the counts of dioceses and parishes (`DashboardController`; a signed-in user is enough) and the
 * institution register of every diocese (`InstitutionController.GetInstitutionSummary`, feature 18; asked only when the role may read the Institutions page).
 * Counts only, never a record; every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const dashboardService = {
  summary: async (): Promise<ApiResult<DashboardSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DashboardSummary>>(route('GetDashboardSummary'))),
  institutionSummary: async (): Promise<ApiResult<InstitutionSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionSummary>>(apiPath('parishAcutis', 'Institution', 'GetInstitutionSummary'))),
}
