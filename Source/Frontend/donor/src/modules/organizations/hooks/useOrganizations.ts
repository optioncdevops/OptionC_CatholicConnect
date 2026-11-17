import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { organizationService } from '../services/organizationService'
import type { OrganizationAccessInput, OrganizationCreateInput, OrganizationCreated, OrganizationSummary, OrganizationUpdateInput } from '../types/Organization.types'

/** Query keys of the organisation module: one place, so a mutation invalidates exactly what it changed. */
export const organizationKeys = {
  all: ['organizations'] as const,
  list: (query: PageQuery) => ['organizations', 'list', query] as const,
  detail: (id: number) => ['organizations', 'detail', id] as const,
  logo: (id: number) => ['organizations', 'logo', id] as const,
  accessRights: (query: PageQuery) => ['organizations', 'access-rights', query] as const,
  states: ['organizations', 'lookups', 'states'] as const,
  countries: ['organizations', 'lookups', 'countries'] as const,
}

const ONE_DAY_MS = 24 * 60 * 60_000

export const useOrganizationList = (query: PageQuery) =>
  useQuery({ queryKey: organizationKeys.list(query), queryFn: () => organizationService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useOrganization = (id: number | undefined) =>
  useQuery({ queryKey: organizationKeys.detail(id ?? 0), queryFn: () => organizationService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** The logo file of an organisation (only when it has one); the page turns it into an object URL. */
export const useOrganizationLogo = (id: number | undefined, hasLogo: boolean | undefined) =>
  useQuery({ queryKey: organizationKeys.logo(id ?? 0), queryFn: () => organizationService.logo(id ?? 0), enabled: Boolean(id) && hasLogo === true, retry: false })

/** The access rights list (paged on the server); the previous page stays while the next loads. */
export const useOrganizationAccessRights = (query: PageQuery) =>
  useQuery({ queryKey: organizationKeys.accessRights(query), queryFn: () => organizationService.accessRights(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The states and the countries of the form: small lists that rarely change, fetched once and kept. */
export const useOrganizationStates = () =>
  useQuery({ queryKey: organizationKeys.states, queryFn: () => organizationService.states(), select: (result) => result.data, staleTime: ONE_DAY_MS })
export const useOrganizationCountries = () =>
  useQuery({ queryKey: organizationKeys.countries, queryFn: () => organizationService.countries(), select: (result) => result.data, staleTime: ONE_DAY_MS })

/** An add answers with the `ApiResult` (and the new id) for the page's toast and the logo upload; the lists refetch. */
export function useCreateOrganization() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: OrganizationCreateInput): Promise<ApiResult<OrganizationCreated>> => organizationService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: organizationKeys.all }),
  })
}

export function useUpdateOrganization() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: OrganizationUpdateInput): Promise<ApiResult<null>> => organizationService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: organizationKeys.all }),
  })
}

/** Uploads the logo after a save; the logo and the lists refetch. */
export function useUploadOrganizationLogo() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ organizationId, file }: { organizationId: number; file: File }): Promise<ApiResult<null>> => organizationService.uploadLogo(organizationId, file),
    onSuccess: () => client.invalidateQueries({ queryKey: organizationKeys.all }),
  })
}

export function useSaveOrganizationAccessRights() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: OrganizationAccessInput): Promise<ApiResult<null>> => organizationService.saveAccessRights(input),
    onSuccess: () => client.invalidateQueries({ queryKey: organizationKeys.all }),
  })
}

/** Every organisation that matches the current search and sort, for the export of the whole filtered list (all pages, 100 rows at a time). */
export const loadAllOrganizations = (query: PageQuery): Promise<OrganizationSummary[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await organizationService.list({ ...query, pageNumber, pageSize })).data)
