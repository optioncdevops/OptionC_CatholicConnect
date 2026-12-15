import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { invalidateScopeLists } from '@app/config/crossModuleCache'
import { dioceseService } from '../services/dioceseService'
import type { DioceseCreateInput, DioceseListQuery, DioceseSummary, DioceseUpdateInput, DioceseUser, UserLoginTransferRequest } from '../types/Diocese.types'

/** Query keys of the diocese module: one place, so a mutation invalidates exactly what it changed. */
export const dioceseKeys = {
  all: ['dioceses'] as const,
  list: (query: DioceseListQuery) => ['dioceses', 'list', query] as const,
  detail: (id: number) => ['dioceses', 'detail', id] as const,
  options: ['dioceses', 'options'] as const,
  users: (id: number, query: PageQuery) => ['dioceses', 'users', id, query] as const,
  logo: (id: number) => ['dioceses', 'logo', id] as const,
}

export const useDioceseList = (query: DioceseListQuery) =>
  useQuery({ queryKey: dioceseKeys.list(query), queryFn: () => dioceseService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useDiocese = (id: number | undefined) =>
  useQuery({ queryKey: dioceseKeys.detail(id ?? 0), queryFn: () => dioceseService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** The countries and states of the form: the API's lists, fetched once and kept (they rarely change). */
export const useDioceseOptions = () =>
  useQuery({ queryKey: dioceseKeys.options, queryFn: () => dioceseService.options(), select: (result) => result.data, staleTime: 24 * 60 * 60_000 })

/** The users of one diocese (paged on the server), with the diocese name; the previous page stays while the next loads. */
export const useDioceseUsers = (id: number, query: PageQuery) =>
  useQuery({ queryKey: dioceseKeys.users(id, query), queryFn: () => dioceseService.users(id, query), select: (result) => result.data, placeholderData: keepPreviousData, enabled: id > 0 })

/** The logo file of a diocese (only when it has one); the page turns it into an object URL. */
export const useDioceseLogo = (id: number | undefined, hasLogo: boolean | undefined) =>
  useQuery({ queryKey: dioceseKeys.logo(id ?? 0), queryFn: () => dioceseService.logo(id ?? 0), enabled: Boolean(id) && hasLogo === true, retry: false })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists and details refetch. */
export function useCreateDiocese() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: DioceseCreateInput): Promise<ApiResult<number>> => dioceseService.create(input),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: dioceseKeys.all }), invalidateScopeLists(client)])
    },
  })
}

/** An update answers with the `ApiResult` for the page's toast; the logo of the diocese refetches too. */
export function useUpdateDiocese(id: number | undefined) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: DioceseUpdateInput): Promise<ApiResult<null>> => dioceseService.update(id ?? 0, input),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: dioceseKeys.all }), invalidateScopeLists(client)])
    },
  })
}

export function useDeleteDiocese() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => dioceseService.remove(id),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: dioceseKeys.all }), invalidateScopeLists(client)])
    },
  })
}

/** Creates the single-use login transfer of a diocese; the page opens the portal address of the answer in a new tab. */
export const useCreateDioceseLoginTransfer = () =>
  useMutation({ mutationFn: (id: number) => dioceseService.createLoginTransfer(id) })

/** Creates the single-use login transfer for one user of a diocese; the page opens the portal address of the answer in a new tab. */
export const useCreateDioceseUserLoginTransfer = () =>
  useMutation({ mutationFn: (request: UserLoginTransferRequest) => dioceseService.createUserLoginTransfer(request) })

/** Every diocese that matches the current search and sort, for the export of the whole filtered list (all pages, 100 rows at a time). */
export const loadAllDioceses = (query: DioceseListQuery): Promise<DioceseSummary[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await dioceseService.list({ ...query, pageNumber, pageSize })).data)

/** Every user of one diocese that matches the current search and sort, for the export of the whole filtered list. */
export const loadAllDioceseUsers = (id: number, query: PageQuery): Promise<DioceseUser[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await dioceseService.users(id, { ...query, pageNumber, pageSize })).data)
