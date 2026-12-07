import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { InstitutionSummary } from '../types/Dashboard.types'

/**
 * The figures of the Parish Acutis dashboard: the institution register of every diocese (`InstitutionController.GetInstitutionSummary`, feature 17; the
 * dashboard asks only when the role may read the Institutions page). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const dashboardService = {
  institutionSummary: async (): Promise<ApiResult<InstitutionSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionSummary>>(apiPath('parishAcutis', 'Institution', 'GetInstitutionSummary'))),
}
