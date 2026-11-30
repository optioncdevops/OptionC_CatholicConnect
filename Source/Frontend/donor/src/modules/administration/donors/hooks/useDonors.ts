import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { donorService } from '../services/donorService'
import type {
  DonorCreateInput, DonorCreated, DonorImportCommitInput, DonorImportCommitted, DonorImportPreview, DonorImportReverted, DonorListQuery, DonorPasswordInput, DonorProfileInput, DonorRightsInput,
  DonorRoleInput, DonorSummary, DonorUpdateInput, GroupDonationQuery,
} from '../types/Donor.types'

/** Query keys of the donor module: one place, so a mutation invalidates exactly what it changed. */
export const donorKeys = {
  all: ['donors'] as const,
  list: (query: DonorListQuery) => ['donors', 'list', query] as const,
  dateRange: ['donors', 'date-range'] as const,
  detail: (id: number) => ['donors', 'detail', id] as const,
  photo: (id: number) => ['donors', 'photo', id] as const,
  groups: (query: PageQuery) => ['donors', 'groups', query] as const,
  groupMembers: (groupId: number) => ['donors', 'group-members', groupId] as const,
  groupDonations: (query: GroupDonationQuery) => ['donors', 'group-donations', query] as const,
  rights: (query: PageQuery) => ['donors', 'rights', query] as const,
  myProfile: ['donors', 'my-profile'] as const,
  myPhoto: ['donors', 'my-profile', 'photo'] as const,
  states: ['donors', 'lookups', 'states'] as const,
  countries: ['donors', 'lookups', 'countries'] as const,
  revertList: (query: PageQuery) => ['donors', 'revert-list', query] as const,
}

const ONE_DAY_MS = 24 * 60 * 60_000

/** The default range of the Joined Date filter, read once when the list opens. */
export const useDonorDateRange = () =>
  useQuery({ queryKey: donorKeys.dateRange, queryFn: () => donorService.dateRange(), select: (result) => result.data })

export const useDonorList = (query: DonorListQuery, enabled = true) =>
  useQuery({ queryKey: donorKeys.list(query), queryFn: () => donorService.list(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

export const useDonor = (id: number | undefined) =>
  useQuery({ queryKey: donorKeys.detail(id ?? 0), queryFn: () => donorService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** A donor's photo (only when the donor has one); the page turns it into an object URL. */
export const useDonorPhoto = (id: number | undefined, hasPhoto: boolean | undefined) =>
  useQuery({ queryKey: donorKeys.photo(id ?? 0), queryFn: () => donorService.photo(id ?? 0), enabled: Boolean(id) && hasPhoto === true, retry: false })

export const useDonorGroups = (query: PageQuery) =>
  useQuery({ queryKey: donorKeys.groups(query), queryFn: () => donorService.groups(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useDonorGroupMembers = (groupId: number | undefined) =>
  useQuery({ queryKey: donorKeys.groupMembers(groupId ?? 0), queryFn: () => donorService.groupMembers(groupId ?? 0), select: (result) => result.data, enabled: Boolean(groupId) })

/** One page of the donations made for a group; idle while no group is chosen. */
export const useGroupDonations = (query: GroupDonationQuery) =>
  useQuery({ queryKey: donorKeys.groupDonations(query), queryFn: () => donorService.groupDonations(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled: query.groupId > 0 })

export const useDonorRights = (query: PageQuery) =>
  useQuery({ queryKey: donorKeys.rights(query), queryFn: () => donorService.rights(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useMyProfile = () =>
  useQuery({ queryKey: donorKeys.myProfile, queryFn: () => donorService.myProfile(), select: (result) => result.data })

export const useMyPhoto = (hasPhoto: boolean | undefined) =>
  useQuery({ queryKey: donorKeys.myPhoto, queryFn: () => donorService.myPhoto(), enabled: hasPhoto === true, retry: false })

/** The states and the countries of the address selects: small lists that rarely change, fetched once and kept. */
export const useDonorStates = () =>
  useQuery({ queryKey: donorKeys.states, queryFn: () => donorService.states(), select: (result) => result.data, staleTime: ONE_DAY_MS })
export const useDonorCountries = () =>
  useQuery({ queryKey: donorKeys.countries, queryFn: () => donorService.countries(), select: (result) => result.data, staleTime: ONE_DAY_MS })

/** Every mutation of the module refetches the donor queries it may have changed. */
function useDonorMutation<TInput, TResult>(mutationFn: (input: TInput) => Promise<ApiResult<TResult>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn, onSuccess: () => client.invalidateQueries({ queryKey: donorKeys.all }) })
}

export const useCreateDonor = () => useDonorMutation((input: DonorCreateInput): Promise<ApiResult<DonorCreated>> => donorService.create(input))
export const useUpdateDonor = () => useDonorMutation((input: DonorUpdateInput) => donorService.update(input))
export const useSetDonorPassword = () => useDonorMutation((input: DonorPasswordInput) => donorService.setPassword(input))
export const useDeleteDonor = () => useDonorMutation((donorId: number) => donorService.remove(donorId))
export const useChangeDonorRole = () => useDonorMutation((input: DonorRoleInput) => donorService.changeRole(input))
export const useUploadDonorPhoto = () => useDonorMutation(({ donorId, file }: { donorId: number; file: File }) => donorService.uploadPhoto(donorId, file))
export const useSaveDonorRights = () => useDonorMutation((input: DonorRightsInput) => donorService.saveRights(input))
export const useUpdateMyProfile = () => useDonorMutation((input: DonorProfileInput) => donorService.updateMyProfile(input))
export const useUploadMyPhoto = () => useDonorMutation((file: File) => donorService.uploadMyPhoto(file))

/** One page of the Revert Last Import list; `enabled` false keeps it idle (the dialog is closed). */
export const useDonorRevertList = (query: PageQuery, enabled = true) =>
  useQuery({ queryKey: donorKeys.revertList(query), queryFn: () => donorService.revertList(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** Downloads the import template; the page saves the returned file. */
export const useDownloadDonorImportTemplate = () =>
  useMutation({ mutationFn: (): Promise<Blob> => donorService.importTemplate() })

/** Reads the chosen workbook on the server; nothing is saved. */
export const useValidateDonorImport = () =>
  useMutation({ mutationFn: (file: File): Promise<ApiResult<DonorImportPreview>> => donorService.importValidate(file) })

/** Imports the edited rows; the donor lists and the revert list refetch. */
export const useCommitDonorImport = () => useDonorMutation((input: DonorImportCommitInput): Promise<ApiResult<DonorImportCommitted>> => donorService.importCommit(input))

/** Reverts the last import; the donor lists and the revert list refetch. */
export const useRevertDonorImport = () => useDonorMutation<void, DonorImportReverted>(() => donorService.revertImport())

/** Every donor that matches the current search, sort and dates, for the export of the whole filtered list (all pages, 100 rows at a time). */
export const loadAllDonors = (query: DonorListQuery): Promise<DonorSummary[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await donorService.list({ ...query, pageNumber, pageSize })).data)
