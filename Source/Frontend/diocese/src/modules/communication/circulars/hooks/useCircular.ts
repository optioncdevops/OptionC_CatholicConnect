import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { circularService } from '../services/circularService'
import type { CircularInput, CircularQuery, CircularStatusInput, CircularSupersedeQuery, CircularSupportDataInput, CircularUpdateInput } from '../types/Circular.types'

/** Query keys of the Circulars module; the list key holds the whole query. */
export const circularKeys = {
  all: ['circulars'] as const,
  list: (query: CircularQuery) => ['circulars', 'list', query] as const,
  detail: (id: number) => ['circulars', 'detail', id] as const,
  options: ['circulars', 'options'] as const,
  supersede: (query: CircularSupersedeQuery) => ['circulars', 'supersede', query] as const,
}

/** Refreshes every circular query after a change. */
export const useCircularRefresh = () => {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: circularKeys.all })
}

/** One page of the visible circulars; the previous rows stay on screen while the next page loads. */
export const useCircularList = (query: CircularQuery) =>
  useQuery({ queryKey: circularKeys.list(query), queryFn: () => circularService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One circular with its audience, its files and its acknowledgment, read every time the form or the view opens. */
export const useCircularItem = (id: number | undefined) =>
  useQuery({ queryKey: circularKeys.detail(id ?? 0), queryFn: () => circularService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The categories, the issuers, the languages, the roles and (in the Diocese portal) the parishes of the form and the filters. */
export const useCircularOptions = () =>
  useQuery({ queryKey: circularKeys.options, queryFn: () => circularService.options(), select: (result) => result.data })

/** The earlier circulars the circular may supersede, searched on the server as the user types (at most 20). */
export const useCircularSupersedeOptions = (query: CircularSupersedeQuery, enabled: boolean) =>
  useQuery({ queryKey: circularKeys.supersede(query), queryFn: () => circularService.supersedeOptions(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** Reads the circular file as a `Blob` for the page to save. */
export function useCircularFileDownload() {
  return useMutation({ mutationFn: (circularId: number): Promise<Blob> => circularService.circularFile(circularId) })
}

/** Reads one attachment as a `Blob` for the page to save. */
export function useCircularAttachmentDownload() {
  return useMutation({ mutationFn: ({ circularId, fileId }: { circularId: number; fileId: number }): Promise<Blob> => circularService.attachment(circularId, fileId) })
}

export function useCreateCircular() {
  const refresh = useCircularRefresh()
  return useMutation({ mutationFn: (input: CircularInput): Promise<ApiResult<number>> => circularService.create(input), onSuccess: refresh })
}

export function useUpdateCircular() {
  const refresh = useCircularRefresh()
  return useMutation({ mutationFn: (input: CircularUpdateInput): Promise<ApiResult<null>> => circularService.update(input), onSuccess: refresh })
}

export function useDeleteCircular() {
  const refresh = useCircularRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => circularService.remove(id), onSuccess: refresh })
}

export function useSetCircularStatus() {
  const refresh = useCircularRefresh()
  return useMutation({ mutationFn: (input: CircularStatusInput): Promise<ApiResult<null>> => circularService.setStatus(input), onSuccess: refresh })
}

export function useUploadCircularFile() {
  const refresh = useCircularRefresh()
  return useMutation({ mutationFn: ({ circularId, file }: { circularId: number; file: File }): Promise<ApiResult<null>> => circularService.uploadCircularFile(circularId, file), onSuccess: refresh })
}

export function useRemoveCircularFile() {
  const refresh = useCircularRefresh()
  return useMutation({ mutationFn: (circularId: number): Promise<ApiResult<null>> => circularService.removeCircularFile(circularId), onSuccess: refresh })
}

export function useUploadCircularAttachment() {
  const refresh = useCircularRefresh()
  return useMutation({ mutationFn: ({ circularId, file }: { circularId: number; file: File }): Promise<ApiResult<null>> => circularService.uploadAttachment(circularId, file), onSuccess: refresh })
}

export function useRemoveCircularAttachment() {
  const refresh = useCircularRefresh()
  return useMutation({ mutationFn: ({ circularId, fileId }: { circularId: number; fileId: number }): Promise<ApiResult<null>> => circularService.removeAttachment(circularId, fileId), onSuccess: refresh })
}

/** Adds a circular issuer or category (quick add of the form): the form options are read again before the call returns, so the new row can be selected at once. */
export function useCreateCircularSupportData() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CircularSupportDataInput): Promise<ApiResult<number>> => circularService.createSupportData(input),
    onSuccess: () => client.invalidateQueries({ queryKey: circularKeys.options }),
  })
}
