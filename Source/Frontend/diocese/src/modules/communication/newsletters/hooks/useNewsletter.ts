import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { newsletterService } from '../services/newsletterService'
import type { NewsletterCurrentInput, NewsletterInput, NewsletterQuery, NewsletterSupportDataInput, NewsletterUpdateInput } from '../types/Newsletter.types'
import { CURRENT_ISSUES_QUERY } from '../utils/newsletterUtils'

/** Query keys of the Newsletter module; the list key holds the whole query. */
export const newsletterKeys = {
  all: ['newsletters'] as const,
  list: (query: NewsletterQuery) => ['newsletters', 'list', query] as const,
  detail: (id: number) => ['newsletters', 'detail', id] as const,
  options: ['newsletters', 'options'] as const,
  cover: (id: number) => ['newsletters', 'cover', id] as const,
}

const useRefresh = () => {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: newsletterKeys.all })
}

/** One page of the visible newsletters; the previous rows stay on screen while the next page loads. */
export const useNewsletterList = (query: NewsletterQuery) =>
  useQuery({ queryKey: newsletterKeys.list(query), queryFn: () => newsletterService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The current issue of each publication (one per publication and owner, so the list stays small). */
export const useCurrentNewsletters = () =>
  useQuery({ queryKey: newsletterKeys.list(CURRENT_ISSUES_QUERY), queryFn: () => newsletterService.list(CURRENT_ISSUES_QUERY), select: (result) => result.data })

/** One newsletter with its audience and its file, read every time the form or the view opens. */
export const useNewsletterItem = (id: number | undefined) =>
  useQuery({ queryKey: newsletterKeys.detail(id ?? 0), queryFn: () => newsletterService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The publications, the roles and (in the Diocese portal) the parishes of the form and the filters. */
export const useNewsletterOptions = () =>
  useQuery({ queryKey: newsletterKeys.options, queryFn: () => newsletterService.options(), select: (result) => result.data })

/** The cover of a newsletter as a `Blob` (only when it has one). */
export const useNewsletterCover = (id: number, enabled: boolean) =>
  useQuery({ queryKey: newsletterKeys.cover(id), queryFn: () => newsletterService.cover(id), enabled })

/** Reads the issue file as a `Blob` for the page to save. */
export function useNewsletterIssueFileDownload() {
  return useMutation({ mutationFn: (newsletterId: number): Promise<Blob> => newsletterService.issueFile(newsletterId) })
}

export function useCreateNewsletter() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: NewsletterInput): Promise<ApiResult<number>> => newsletterService.create(input), onSuccess: refresh })
}

export function useUpdateNewsletter() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: NewsletterUpdateInput): Promise<ApiResult<null>> => newsletterService.update(input), onSuccess: refresh })
}

export function useDeleteNewsletter() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => newsletterService.remove(id), onSuccess: refresh })
}

export function useSetCurrentNewsletter() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: NewsletterCurrentInput): Promise<ApiResult<null>> => newsletterService.setCurrent(input), onSuccess: refresh })
}

export function useUploadNewsletterCover() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: ({ newsletterId, file }: { newsletterId: number; file: File }): Promise<ApiResult<null>> => newsletterService.uploadCover(newsletterId, file), onSuccess: refresh })
}

export function useRemoveNewsletterCover() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (newsletterId: number): Promise<ApiResult<null>> => newsletterService.removeCover(newsletterId), onSuccess: refresh })
}

export function useUploadNewsletterIssueFile() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: ({ newsletterId, file }: { newsletterId: number; file: File }): Promise<ApiResult<null>> => newsletterService.uploadIssueFile(newsletterId, file), onSuccess: refresh })
}

export function useRemoveNewsletterIssueFile() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (newsletterId: number): Promise<ApiResult<null>> => newsletterService.removeIssueFile(newsletterId), onSuccess: refresh })
}

/** Adds a newsletter publication (quick add of the form): the form options are read again before the call returns, so the new publication can be selected at once. */
export function useCreateNewsletterPublication() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: NewsletterSupportDataInput): Promise<ApiResult<number>> => newsletterService.createSupportData(input),
    onSuccess: () => client.invalidateQueries({ queryKey: newsletterKeys.options }),
  })
}
