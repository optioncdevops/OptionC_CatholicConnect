import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  DonorCreateInput, DonorCreated, DonorDateRange, DonorGroup, DonorGroupMember, GroupDonationPage, GroupDonationQuery, DonorImportCommitInput, DonorImportCommitted, DonorImportPreview, DonorImportReverted, DonorListQuery,
  DonorPasswordInput, DonorProfile, DonorProfileInput, DonorRevertItem, DonorRight, DonorRightsInput, DonorRoleInput, DonorSummary, DonorUpdateInput, LookupItem,
} from '../types/Donor.types'

const route = (action: string) => apiPath('donor', 'Donor', action)
const profileRoute = (action: string) => apiPath('donor', 'Profile', action)
const lookupRoute = (action: string) => apiPath('donor', 'Lookup', action)
const importRoute = (action: string) => apiPath('donor', 'DonorImport', action)
const donationRoute = (action: string) => apiPath('donor', 'Donation', action)

/**
 * The donors of the signed-in Admin's organisation (Donor API, `DonorController`, Admin only; the organisation is the token's) and the signed-in
 * user's own profile (`ProfileController`, Admin and Donor). Lists are paged, sorted and searched on the server (rule F-14), ids travel in the
 * query string, a save is JSON and a photo is a separate multipart upload. Every method returns an `ApiResult` with the API's message
 * (rule F-11), except the photos and the import template, which are the files themselves. The Import Donors wizard and Revert Last Import
 * call `DonorImportController` (Admin only).
 */
export const donorService = {
  /** The default range of the list's Joined Date filter (the earliest and latest joined date of the listed donors). */
  dateRange: async (): Promise<ApiResult<DonorDateRange>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DonorDateRange>>(route('GetDateRange'))),

  list: async (query: DonorListQuery): Promise<ApiResult<PagedResult<DonorSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DonorSummary>>>(route('GetList'), { params: query })),

  get: async (donorId: number): Promise<ApiResult<DonorProfile>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DonorProfile>>(route('GetById'), { params: { donorId } })),

  /** Adds a donor: a new account, an existing account joined to the organisation, or a deleted member restored (the outcome says which). */
  create: async (input: DonorCreateInput): Promise<ApiResult<DonorCreated>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<DonorCreated>>(route('Create'), input)),

  update: async (input: DonorUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('Update'), input)),

  setPassword: async (input: DonorPasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetPassword'), input)),

  remove: async (donorId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('Delete'), { params: { donorId } })),

  /** Promotes a donor to Admin (2) or demotes an Admin promoted from donor (3); the server enforces the legacy rules. */
  changeRole: async (input: DonorRoleInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ChangeRole'), input)),

  /** Replaces a donor's photo (multipart fields `donorId` and `file`). */
  uploadPhoto: async (donorId: number, file: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.upload<ApiResponse<null>>(route('UploadPhoto'), toFormData({ donorId, file }))),

  /** A donor's photo as an image (it needs the bearer token, so an `<img src>` cannot fetch it); a donor without a photo is a 404. */
  photo: async (donorId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetPhoto'), { params: { donorId }, responseType: 'blob', skipRetry: true }),

  groups: async (query: PageQuery): Promise<ApiResult<PagedResult<DonorGroup>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DonorGroup>>>(route('GetGroups'), { params: query })),

  groupMembers: async (groupId: number): Promise<ApiResult<DonorGroupMember[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DonorGroupMember[]>>(route('GetGroupMembers'), { params: { groupId } })),

  /** The donations made for a group of the organisation (`DonationController`, paged, sorted by `date`), with the total. */
  groupDonations: async (query: GroupDonationQuery): Promise<ApiResult<GroupDonationPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<GroupDonationPage>>(donationRoute('GetGroupDonations'), { params: query })),

  rights: async (query: PageQuery): Promise<ApiResult<PagedResult<DonorRight>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DonorRight>>>(route('GetRights'), { params: query })),

  saveRights: async (input: DonorRightsInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveRights'), input)),

  /** The signed-in user's own profile and My History. */
  myProfile: async (): Promise<ApiResult<DonorProfile>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DonorProfile>>(profileRoute('Get'))),

  /** Saves the signed-in user's own profile (the e-mail cannot change). */
  updateMyProfile: async (input: DonorProfileInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(profileRoute('Update'), input)),

  uploadMyPhoto: async (file: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.upload<ApiResponse<null>>(profileRoute('UploadPhoto'), toFormData({ file }))),

  myPhoto: async (): Promise<Blob> =>
    await httpClient.get<Blob>(profileRoute('GetPhoto'), { responseType: 'blob', skipRetry: true }),

  /** The states of the State selects (the profile stores the id). */
  states: async (): Promise<ApiResult<LookupItem[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LookupItem[]>>(lookupRoute('GetStates'))),

  /** The countries of the Country selects (the profile stores the id), the United States first. */
  countries: async (): Promise<ApiResult<LookupItem[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LookupItem[]>>(lookupRoute('GetCountries'))),

  /** The Import Donors template (`DonorImport.xlsx`, the 19 headers) as a file; it needs the bearer token, so the browser cannot fetch it by link. */
  importTemplate: async (): Promise<Blob> =>
    await httpClient.get<Blob>(importRoute('GetTemplate'), { responseType: 'blob' }),

  /** Reads a workbook on the server without saving anything: every row with its errors and e-mail status (a wrong file or header set is a 400). */
  importValidate: async (file: File): Promise<ApiResult<DonorImportPreview>> =>
    unwrapEnvelope(await httpClient.upload<ApiResponse<DonorImportPreview>>(importRoute('Validate'), toFormData({ file }))),

  /** Imports the edited rows in one transaction; the server checks them again (rows with errors are a 422 whose body holds the preview). */
  importCommit: async (input: DonorImportCommitInput): Promise<ApiResult<DonorImportCommitted>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<DonorImportCommitted>>(importRoute('Commit'), input)),

  /** One page of the accounts and memberships the last import created (accounts with a donation are left out). */
  revertList: async (query: PageQuery): Promise<ApiResult<PagedResult<DonorRevertItem>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DonorRevertItem>>>(importRoute('GetRevertList'), { params: query })),

  /** Reverts the last import (soft delete, one transaction); nothing left to revert is a 404. */
  revertImport: async (): Promise<ApiResult<DonorImportReverted>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<DonorImportReverted>>(importRoute('Revert'))),
}
