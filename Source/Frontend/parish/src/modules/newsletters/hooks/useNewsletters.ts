import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { newsletterService } from '../services/newsletterService'
import type { NewsletterInput, NewsletterQuery } from '../types/Newsletter.types'

/** Query keys of the Newsletters module; the list key holds the whole query. */
export const newsletterKeys = {
  all: ['newsletters'] as const,
  list: (query: NewsletterQuery) => ['newsletters', 'list', query] as const,
}

/** One page of the newsletters; the previous rows stay on screen while the next page loads. */
export const useNewsletters = (query: NewsletterQuery) =>
  useQuery({ queryKey: newsletterKeys.list(query), queryFn: () => newsletterService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** Reads the file of a newsletter for the page to save. */
export function useNewsletterFile() {
  return useMutation({ mutationFn: (id: number): Promise<Blob> => newsletterService.file(id) })
}

/** An add (no id) or an update answers with the `ApiResult`; the list refetches. */
export function useSaveNewsletter() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: NewsletterInput): Promise<ApiResult<number | null>> => (input.id === undefined ? newsletterService.create(input) : newsletterService.update(input)),
    onSuccess: () => client.invalidateQueries({ queryKey: newsletterKeys.all }),
  })
}

export function useDeleteNewsletter() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => newsletterService.remove(id), onSuccess: () => client.invalidateQueries({ queryKey: newsletterKeys.all }) })
}