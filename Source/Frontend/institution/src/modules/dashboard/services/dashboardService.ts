import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { DashboardComplianceCounts, DashboardCounts, InstitutionSession } from '../types/Dashboard.types'

/** The dashboard of the Institution portal (Institution API): the institution and the role of the session, and the counts of `Dashboard/GetDashboard` (feature 1, IN3-7). */
export const dashboardService = {
  /** The session of the signed-in user: the institution of the token (name, type, diocese) and the role in it. */
  session: async (): Promise<ApiResult<InstitutionSession>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionSession>>(apiPath('institution', 'Authentication', 'GetSession'))),

  /** The counts of the institution: current staff, staff who can sign in, documents (and those expiring within 90 days), job roles. Needs the Dashboard right. */
  counts: async (): Promise<ApiResult<DashboardCounts>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DashboardCounts>>(apiPath('institution', 'Dashboard', 'GetDashboard'))),

  /** The Compliance Renewals card: the items overdue and due within 90 days. Needs the Compliance Renewals right (feature 6), not the Dashboard right. */
  compliance: async (): Promise<ApiResult<DashboardComplianceCounts>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DashboardComplianceCounts>>(apiPath('institution', 'ComplianceRenewal', 'GetComplianceSummary'))),
}
