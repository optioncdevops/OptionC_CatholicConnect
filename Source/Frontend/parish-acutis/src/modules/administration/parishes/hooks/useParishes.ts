import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { invalidateScopeLists } from '@app/config/crossModuleCache'
import { parishService } from '../services/parishService'
import type { ParishCreateInput, ParishListQuery, ParishSummary, ParishUpdateInput, ParishUser, UserLoginTransferRequest } from '../types/Parish.types'

/** Query keys of the parish module: one place, so a mutation invalidates exactly what it changed. */
export const parishKeys = {
  all: ['parishes'] as const,
  list: (query: ParishListQuery) => ['parishes', 'list', query] as const,
  detail: (id: number) => ['parishes', 'detail', id] as const,
  options: (dioceseId: number | undefined) => ['parishes', 'options', dioceseId ?? 0] as const,
  users: (id: number, query: PageQuery) => ['parishes', 'users', id, query] as const,
  logo: (id: number) => ['parishes', 'logo', id] as const,
}

const DAY = 24 * 60 * 60_000

/** One page of the parish list (paged, sorted and searched on the server); the previous page stays while the next loads. */
export const useParishList =(query: ParishListQuery) =>
  useQuery({ queryKey: parishKeys.list(query), queryFn: () => parishService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One parish for the edit form (runs only when an id is given). */
export const useParish =(id: number | undefined) =>
  useQuery({ queryKey: parishKeys.detail(id ?? 0), queryFn: () => parishService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/**
 * The dioceses, countries and states (always) and the free pastors and the clergy of `dioceseId` (empty without a diocese), fetched once
 * per diocese and kept (the lists rarely change). `enabled` false skips the call (the add form asks for the person lists only after a diocese is chosen).
 */
export const useParishOptions = (dioceseId?: number, enabled = true) =>
  useQuery({ queryKey: parishKeys.options(dioceseId), queryFn: () => parishService.options(dioceseId), select: (result) => result.data, staleTime: DAY, enabled })

/** The users of one parish (paged on the server), with the parish and diocese names; the previous page stays while the next loads. */
export const useParishUsers = (id: number, query: PageQuery) =>
  useQuery({ queryKey: parishKeys.users(id, query), queryFn: () => parishService.users(id, query), select: (result) => result.data, placeholderData: keepPreviousData, enabled: id > 0 })

/** The logo file of a parish (only when it has one); the page turns it into an object URL. */
export const useParishLogo = (id: number | undefined, hasLogo: boolean | undefined) =>
  useQuery({ queryKey: parishKeys.logo(id ?? 0), queryFn: () => parishService.logo(id ?? 0), enabled: Boolean(id) && hasLogo === true, retry: false })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists and details refetch. */
export function useCreateParish() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ParishCreateInput): Promise<ApiResult<number>> => parishService.create(input),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: parishKeys.all }), invalidateScopeLists(client)])
    },
  })
}

/** An update answers with the `ApiResult` for the page's toast; the logo of the parish refetches too. */
export function useUpdateParish(id: number | undefined) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ParishUpdateInput): Promise<ApiResult<null>> => parishService.update(id ?? 0, input),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: parishKeys.all }), invalidateScopeLists(client)])
    },
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteParish() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => parishService.remove(id),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: parishKeys.all }), invalidateScopeLists(client)])
    },
  })
}

/** Creates the single-use login transfer of a parish; the page opens the portal address of the answer in a new tab. */
export const useCreateParishLoginTransfer = () =>
  useMutation({ mutationFn: (id: number) => parishService.createLoginTransfer(id) })

/** Creates the single-use login transfer for one user of a parish; the page opens the portal address of the answer in a new tab. */
export const useCreateParishUserLoginTransfer = () =>
  useMutation({ mutationFn: (request: UserLoginTransferRequest) => parishService.createUserLoginTransfer(request) })

/** Every parish that matches the current search, sort and diocese filter, for the export of the whole filtered list (all pages, 100 rows at a time). */
export const loadAllParishes = (query: ParishListQuery): Promise<ParishSummary[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await parishService.list({ ...query, pageNumber, pageSize })).data)

/** Every user of one parish that matches the current search and sort, for the export of the whole filtered list. */
export const loadAllParishUsers = (id: number, query: PageQuery): Promise<ParishUser[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await parishService.users(id, { ...query, pageNumber, pageSize })).data)
