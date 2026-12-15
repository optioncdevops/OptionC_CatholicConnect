import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { newsService } from '../services/newsService'
import type { NewsInput, NewsQuery, NewsSupportDataInput, NewsUpdateInput } from '../types/News.types'

/** Query keys of the News module; the list key holds the whole query. */
export const newsKeys = {
  all: ['news'] as const,
  list: (query: NewsQuery) => ['news', 'list', query] as const,
  detail: (id: number) => ['news', 'detail', id] as const,
  options: ['news', 'options'] as const,
  banner: (id: number) => ['news', 'banner', id] as const,
  file: (newsId: number, fileId: number) => ['news', 'file', newsId, fileId] as const,
}

const useRefresh = () => {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: newsKeys.all })
}

/** One page of the visible news; the previous rows stay on screen while the next page loads. */
export const useNewsList = (query: NewsQuery) =>
  useQuery({ queryKey: newsKeys.list(query), queryFn: () => newsService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One news item with its audience, tags and files, read every time the form or the view opens. */
export const useNewsItem = (id: number | undefined) =>
  useQuery({ queryKey: newsKeys.detail(id ?? 0), queryFn: () => newsService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The categories and the roles of the form and the filters. */
export const useNewsOptions = () =>
  useQuery({ queryKey: newsKeys.options, queryFn: () => newsService.options(), select: (result) => result.data })

/** The banner of an item as a `Blob` (only when it has one). */
export const useNewsBanner = (id: number, enabled: boolean) =>
  useQuery({ queryKey: newsKeys.banner(id), queryFn: () => newsService.banner(id), enabled })

/** One gallery image as a `Blob`. */
export const useNewsImage = (newsId: number, fileId: number) =>
  useQuery({ queryKey: newsKeys.file(newsId, fileId), queryFn: () => newsService.file(newsId, fileId) })

/** Opens one attachment: the file comes back as a `Blob` for the page to save. */
export function useNewsFileDownload() {
  return useMutation({ mutationFn: ({ newsId, fileId }: { newsId: number; fileId: number }): Promise<Blob> => newsService.file(newsId, fileId) })
}

export function useCreateNews() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: NewsInput): Promise<ApiResult<number>> => newsService.create(input), onSuccess: refresh })
}

export function useUpdateNews() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: NewsUpdateInput): Promise<ApiResult<null>> => newsService.update(input), onSuccess: refresh })
}

export function useDeleteNews() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => newsService.remove(id), onSuccess: refresh })
}

export function useUploadNewsBanner() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: ({ newsId, file }: { newsId: number; file: File }): Promise<ApiResult<null>> => newsService.uploadBanner(newsId, file), onSuccess: refresh })
}

export function useRemoveNewsBanner() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (newsId: number): Promise<ApiResult<null>> => newsService.removeBanner(newsId), onSuccess: refresh })
}

export function useUploadNewsFile() {
  const refresh = useRefresh()
  return useMutation({
    mutationFn: ({ newsId, kind, file }: { newsId: number; kind: number; file: File }): Promise<ApiResult<number>> => newsService.uploadFile(newsId, kind, file),
    onSuccess: refresh,
  })
}

export function useRemoveNewsFile() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: ({ newsId, fileId }: { newsId: number; fileId: number }): Promise<ApiResult<null>> => newsService.removeFile(newsId, fileId), onSuccess: refresh })
}

/** Adds a news category (quick add of the form): the form options are read again before the call returns, so the new category can be selected at once. */
export function useCreateNewsCategory() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: NewsSupportDataInput): Promise<ApiResult<number>> => newsService.createSupportData(input),
    onSuccess: () => client.invalidateQueries({ queryKey: newsKeys.options }),
  })
}
