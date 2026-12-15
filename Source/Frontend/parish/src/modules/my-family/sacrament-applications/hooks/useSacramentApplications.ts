import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { sacramentApplicationService } from '../services/sacramentApplicationService'
import type { SacramentApplicationInput, SacramentApplicationQuery } from '../types/SacramentApplication.types'

/** Query keys of the Sacrament Applications module: one place, so an application refetches the grid and the options. */
export const sacramentApplicationKeys = {
  all: ['sacrament-applications'] as const,
  list: (query: SacramentApplicationQuery) => ['sacrament-applications', 'list', query] as const,
  options: ['sacrament-applications', 'options'] as const,
}

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const useSacramentApplicationList = (query: SacramentApplicationQuery) =>
  useQuery({ queryKey: sacramentApplicationKeys.list(query), queryFn: () => sacramentApplicationService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** Whether the member heads the family and the members the head may apply for (what each may still be applied for changes with every application). */
export const useSacramentApplicationOptions = () =>
  useQuery({ queryKey: sacramentApplicationKeys.options, queryFn: () => sacramentApplicationService.options(), select: (result) => result.data })

/** A new application answers with the `ApiResult` (and the new id) for the page's toast, and refetches the grid and the options. */
export const useCreateSacramentApplication = () => {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SacramentApplicationInput) => sacramentApplicationService.create(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: sacramentApplicationKeys.all })
    },
  })
}
