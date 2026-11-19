import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  LookupItem, Organization, OrganizationAccessInput, OrganizationAccessRight, OrganizationCreateInput, OrganizationCreated, OrganizationSummary, OrganizationUpdateInput,
} from '../types/Organization.types'

const route = (action: string) => apiPath('donor', 'Organization', action)
const lookupRoute = (action: string) => apiPath('donor', 'Lookup', action)

/**
 * The organisations of the Donor portal (Donor API, `OrganizationController`, SuperAdmin only): the lists are paged, sorted (`name`, `id`,
 * `endDate`) and searched on the server (rule F-14), ids travel in the query string, a save is JSON and the logo is a separate multipart
 * upload. Every method returns an `ApiResult` with the API's message (rule F-11), except `logo`, which is the image file itself.
 */
export const organizationService = {
  list: async (query: PageQuery): Promise<ApiResult<PagedResult<OrganizationSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<OrganizationSummary>>>(route('GetList'), { params: query })),

  get: async (organizationId: number): Promise<ApiResult<Organization>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Organization>>(route('GetById'), { params: { organizationId } })),

  /** Adds an organisation and its first Admin; the answer carries the new id. */
  create: async (input: OrganizationCreateInput): Promise<ApiResult<OrganizationCreated>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<OrganizationCreated>>(route('Create'), input)),

  update: async (input: OrganizationUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('Update'), input)),

  /** Replaces the logo of an organisation (multipart fields `organizationId` and `file`). */
  uploadLogo: async (organizationId: number, file: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.upload<ApiResponse<null>>(route('UploadLogo'), toFormData({ organizationId, file }))),

  /** The logo as an image (it needs the bearer token, so an `<img src>` cannot fetch it); an organisation without a logo is a 404. */
  logo: async (organizationId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetLogo'), { params: { organizationId }, responseType: 'blob', skipRetry: true }),

  /** The organisations whose licence has not ended, with their DMS and Event access. */
  accessRights: async (query: PageQuery): Promise<ApiResult<PagedResult<OrganizationAccessRight>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<OrganizationAccessRight>>>(route('GetAccessRights'), { params: query })),

  saveAccessRights: async (input: OrganizationAccessInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveAccessRights'), input)),

  /** The states of the State select (`code` is the abbreviation the organisation stores). */
  states: async (): Promise<ApiResult<LookupItem[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LookupItem[]>>(lookupRoute('GetStates'))),

  /** The countries of the Country select (the organisation stores the name), the United States first. */
  countries: async (): Promise<ApiResult<LookupItem[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LookupItem[]>>(lookupRoute('GetCountries'))),
}
