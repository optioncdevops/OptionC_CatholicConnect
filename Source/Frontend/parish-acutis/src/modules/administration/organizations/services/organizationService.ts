import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  CfrEnableInput, CfrRunInput, CfrSyncListQuery, CfrSyncOverview, CfrSyncRow, Organization, OrganizationAccessItem, OrganizationAccessRight, OrganizationAccessSaved, OrganizationCreated, OrganizationCreateInput, OrganizationListQuery, OrganizationOptions,
  OrganizationPayment, OrganizationPaymentInput, OrganizationPaymentSaved, OrganizationSummary, OrganizationUpdateInput,
} from '../types/Organization.types'

const route = (action: string) => apiPath('parishAcutis', 'Organization', action)
const accessRoute = (action: string) => apiPath('parishAcutis', 'OrganizationAccessRight', action)
const cfrRoute = (action: string) => apiPath('parishAcutis', 'OrganizationCfrSync', action)
const paymentRoute = (action: string) => apiPath('parishAcutis', 'OrganizationPayment', action)

/**
 * The Donor and Event organisations kept by the Acutis portal (ParishAcutis API: `OrganizationController`, feature 14, and `OrganizationAccessRightController`,
 * feature 15; the API reads and writes the Donor and Event database). Lists are paged on the server; a save is a JSON body; the logo has its own upload and
 * removal (the file stays in this service's file folder, Donor's server reads it). Every method returns an `ApiResult` with the API's message (rule F-11), except
 * `logo`, which is the image file itself.
 */
export const organizationService = {
  list: async (query: OrganizationListQuery): Promise<ApiResult<PagedResult<OrganizationSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<OrganizationSummary>>>(route('GetOrganizations'), { params: query })),

  get: async (organizationId: number): Promise<ApiResult<Organization>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Organization>>(route('GetOrganization'), { params: { organizationId } })),

  options: async (): Promise<ApiResult<OrganizationOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<OrganizationOptions>>(route('GetOrganizationOptions'))),

  create: async (input: OrganizationCreateInput): Promise<ApiResult<OrganizationCreated>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<OrganizationCreated>>(route('SaveOrganization'), input)),

  update: async (input: OrganizationUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateOrganization'), input)),

  /** The logo of an organisation as an image (it needs the bearer token, so an `<img src>` cannot fetch it); one without a logo is a 404. */
  logo: async (organizationId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetOrganizationLogo'), { params: { organizationId }, responseType: 'blob' }),

  /** Uploads the logo (multipart); the server chooses the file name and replaces the previous logo. */
  saveLogo: async (organizationId: number, image: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveOrganizationLogo'), toFormData({ organizationId, image }))),

  removeLogo: async (organizationId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteOrganizationLogo'), { params: { organizationId } })),

  accessRights: async (query: OrganizationListQuery): Promise<ApiResult<PagedResult<OrganizationAccessRight>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<OrganizationAccessRight>>>(accessRoute('GetOrganizationAccessRights'), { params: query })),

  saveAccessRights: async (items: OrganizationAccessItem[]): Promise<ApiResult<OrganizationAccessSaved>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<OrganizationAccessSaved>>(accessRoute('SaveOrganizationAccessRights'), { items })),
}

/**
 * The CFR sync of a Donor and Event organisation (ParishAcutis API, `OrganizationCfrSyncController`, feature 14; the EDCommon CFR sync of Donor, moved here): the
 * status, the table of who is migrated, the Enable CFR switch and Sync Users. The organisation is the one chosen on the screen and travels in the request. A save or
 * retry that CFR refuses answers 422 with the API's message, which the page shows unchanged (rule F-11).
 */
export const cfrSyncService = {
  /** The Enable CFR flag, the overall status, the Admin account that is sent and the latest result of each push. */
  status: async (organizationId: number): Promise<ApiResult<CfrSyncOverview>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CfrSyncOverview>>(cfrRoute('GetCfrSyncStatus'), { params: { organizationId } })),

  /** Turns Enable CFR on (the API then pushes the organisation and its primary administrator) or off. */
  setEnabled: async (input: CfrEnableInput): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<unknown>>(cfrRoute('UpdateCfrEnabled'), input)),

  /** One page of the organisation and its eligible users with the CFR status of each (paged, searched and sorted on the server). */
  list: async (organizationId: number, query: CfrSyncListQuery): Promise<ApiResult<PagedResult<CfrSyncRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CfrSyncRow>>>(cfrRoute('GetCfrSyncList'), { params: { ...query, organizationId } })),

  /** Sends the organisation (when it is not synced) and the users to CFR: the chosen ones, or the next batch of users that are not synced yet. */
  run: async (input: CfrRunInput): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<unknown>>(cfrRoute('RunCfrSync'), input)),
}

/**
 * The MattMoney payment settings of a Donor and Event organisation (ParishAcutis API, `OrganizationPaymentController`, feature 14; moved from Donor's Payment Settings
 * page, owner decision 2026-12-01). The keys are write-only: the read says only whether one is stored, a save with an empty key keeps it. The API checks a new
 * Organization Key with MattMoney and answers the message the page shows unchanged (rule F-11).
 */
export const organizationPaymentService = {
  get: async (organizationId: number): Promise<ApiResult<OrganizationPayment>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<OrganizationPayment>>(paymentRoute('GetOrganizationPayment'), { params: { organizationId } })),

  save: async (input: OrganizationPaymentInput): Promise<ApiResult<OrganizationPaymentSaved>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<OrganizationPaymentSaved>>(paymentRoute('SaveOrganizationPayment'), input)),
}
