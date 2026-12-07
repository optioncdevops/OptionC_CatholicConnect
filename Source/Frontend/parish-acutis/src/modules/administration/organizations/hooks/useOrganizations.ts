import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { cfrSyncService, organizationPaymentService, organizationService } from '../services/organizationService'
import type { CfrEnableInput, CfrRunInput, CfrSyncListQuery, OrganizationAccessItem, OrganizationCreateInput, OrganizationListQuery, OrganizationPaymentInput, OrganizationSummary, OrganizationUpdateInput } from '../types/Organization.types'

/** Query keys of the organisation module. */
export const organizationKeys = {
  all: ['organizations'] as const,
  list: (query: OrganizationListQuery) => ['organizations', 'list', query] as const,
  detail: (organizationId: number) => ['organizations', 'detail', organizationId] as const,
  options: ['organizations', 'options'] as const,
  logo: (organizationId: number) => ['organizations', 'logo', organizationId] as const,
  accessRights: (query: OrganizationListQuery) => ['organizations', 'access-rights', query] as const,
}

export const useOrganizationList = (query: OrganizationListQuery) =>
  useQuery({ queryKey: organizationKeys.list(query), queryFn: () => organizationService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useOrganization = (organizationId: number | undefined) =>
  useQuery({ queryKey: organizationKeys.detail(organizationId ?? 0), queryFn: () => organizationService.get(organizationId ?? 0), select: (result) => result.data, enabled: Boolean(organizationId) })

/** The logo file of an organisation (only when it has one); the page turns it into an object URL. */
export const useOrganizationLogo = (organizationId: number | undefined, hasLogo: boolean | undefined) =>
  useQuery({ queryKey: organizationKeys.logo(organizationId ?? 0), queryFn: () => organizationService.logo(organizationId ?? 0), enabled: Boolean(organizationId) && hasLogo === true, retry: false })

/** The states and countries of the form; they change rarely, so they stay fresh for the session. */
export const useOrganizationOptions = () =>
  useQuery({ queryKey: organizationKeys.options, queryFn: () => organizationService.options(), select: (result) => result.data, staleTime: Infinity })

export const useOrganizationAccessRights = (query: OrganizationListQuery) =>
  useQuery({ queryKey: organizationKeys.accessRights(query), queryFn: () => organizationService.accessRights(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** An add answers with the `ApiResult` for the page's toast; every organisation query refetches. */
export function useCreateOrganization() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: OrganizationCreateInput) => organizationService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: organizationKeys.all }),
  })
}

/** An edit answers with the `ApiResult` for the page's toast; every organisation query refetches. */
export function useUpdateOrganization() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: OrganizationUpdateInput) => organizationService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: organizationKeys.all }),
  })
}

/** Uploads or removes the logo of an organisation (`image` null removes it); every organisation query refetches. */
export function useOrganizationLogoChange() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ organizationId, image }: { organizationId: number; image: File | null }): Promise<ApiResult<null>> =>
      (image ? organizationService.saveLogo(organizationId, image) : organizationService.removeLogo(organizationId)),
    onSuccess: () => client.invalidateQueries({ queryKey: organizationKeys.all }),
  })
}

/** An access-rights save answers with the `ApiResult` for the page's toast; every organisation query refetches. */
export function useSaveOrganizationAccessRights() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (items: OrganizationAccessItem[]) => organizationService.saveAccessRights(items),
    onSuccess: () => client.invalidateQueries({ queryKey: organizationKeys.all }),
  })
}

/** Every organisation that matches the current search and sort, for the export of the whole list (all pages, 100 rows at a time). */
export const loadAllOrganizations = (query: OrganizationListQuery): Promise<OrganizationSummary[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await organizationService.list({ ...query, pageNumber, pageSize })).data)

/** Query keys of the CFR sync of one organisation: the status and the table of who is migrated share the prefix, so one invalidation refreshes both. */
export const cfrSyncKeys = {
  organization: (organizationId: number) => ['organizations', 'cfr-sync', organizationId] as const,
  status: (organizationId: number) => ['organizations', 'cfr-sync', organizationId, 'status'] as const,
  list: (organizationId: number, query: CfrSyncListQuery) => ['organizations', 'cfr-sync', organizationId, 'list', query] as const,
}

/** The CFR sync status of an organisation, read from the API every time the tab opens. */
export const useCfrSyncStatus = (organizationId: number) =>
  useQuery({ queryKey: cfrSyncKeys.status(organizationId), queryFn: () => cfrSyncService.status(organizationId), select: (result) => result.data, gcTime: 0, refetchOnWindowFocus: false })

/** One page of the organisation and its eligible users with the CFR status of each (server paged, filtered by the status tab; the whole query is in the key); the previous page stays while the next loads. */
export const useCfrSyncList = (organizationId: number, query: CfrSyncListQuery) =>
  useQuery({ queryKey: cfrSyncKeys.list(organizationId, query), queryFn: () => cfrSyncService.list(organizationId, query), select: (result) => result.data, placeholderData: keepPreviousData, gcTime: 0, refetchOnWindowFocus: false })

/** Enable CFR on or off. The status and the table refetch whether the call was accepted or refused, because a refused push after the save still changes them. */
export function useSetCfrEnabled() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CfrEnableInput): Promise<ApiResult<unknown>> => cfrSyncService.setEnabled(input),
    onSettled: (_result, _error, input) => client.invalidateQueries({ queryKey: cfrSyncKeys.organization(input.organizationId) }),
  })
}

/** Sync Users, or the Retry of one row; the status and the table refetch whether the call was accepted or refused. */
export function useRunCfrSync() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CfrRunInput): Promise<ApiResult<unknown>> => cfrSyncService.run(input),
    onSettled: (_result, _error, input) => client.invalidateQueries({ queryKey: cfrSyncKeys.organization(input.organizationId) }),
  })
}

/** Query key of the payment settings of one organisation. */
export const organizationPaymentKeys = {
  detail: (organizationId: number) => ['organizations', 'payment', organizationId] as const,
}

/** The payment settings of an organisation (never a key), read from the API every time the tab opens. */
export const useOrganizationPayment = (organizationId: number) =>
  useQuery({ queryKey: organizationPaymentKeys.detail(organizationId), queryFn: () => organizationPaymentService.get(organizationId), select: (result) => result.data, gcTime: 0, refetchOnWindowFocus: false })

/** A Payment Settings save answers with the `ApiResult` for the page's toast; the settings of that organisation refetch. */
export function useSaveOrganizationPayment() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: OrganizationPaymentInput) => organizationPaymentService.save(input),
    onSuccess: (_result, input) => client.invalidateQueries({ queryKey: organizationPaymentKeys.detail(input.organizationId) }),
  })
}
