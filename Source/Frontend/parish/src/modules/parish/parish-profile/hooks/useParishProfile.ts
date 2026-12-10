import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { parishProfileService } from '../services/parishProfileService'
import type { ParishProfileUpdateInput, PastorHistoryQuery } from '../types/ParishProfile.types'

/** Query keys of the Parish module: one place, so a save invalidates the profile and drops the logo. */
export const parishProfileKeys = {
  all: ['parish-profile'] as const,
  detail: ['parish-profile', 'detail'] as const,
  options: ['parish-profile', 'options'] as const,
  cluster: ['parish-profile', 'cluster'] as const,
  logo: ['parish-profile', 'logo'] as const,
  pastorHistory: (query: PastorHistoryQuery) => ['parish-profile', 'pastor-history', query] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** The parish with its clergy as the API knows it now. */
export const useParishProfile = () => useQuery({ queryKey: parishProfileKeys.detail, queryFn: () => parishProfileService.get(), select: (result) => result.data })

/** The cluster card of the Parish page (Cluster null when the parish is in no cluster). */
export const useParishCluster = () => useQuery({ queryKey: parishProfileKeys.cluster, queryFn: () => parishProfileService.cluster(), select: (result) => result.data })

/** The lists of the edit form (vicariates, pastors, clergy, countries, states): read when the form opens and kept. */
export const useParishProfileOptions = (enabled: boolean) =>
  useQuery({ queryKey: parishProfileKeys.options, queryFn: () => parishProfileService.options(), select: (result) => result.data, enabled, staleTime: FIVE_MINUTES_MS })

/** The logo file (only when the profile says there is one); the page turns it into an object URL. */
export const useParishLogo = (hasLogo: boolean | undefined) =>
  useQuery({ queryKey: parishProfileKeys.logo, queryFn: () => parishProfileService.logo(), enabled: hasLogo === true, retry: false })

/** One page of the pastor history; a page change keeps the previous rows while the next page loads. */
export const usePastorHistory = (query: PastorHistoryQuery) =>
  useQuery({ queryKey: parishProfileKeys.pastorHistory(query), queryFn: () => parishProfileService.pastorHistory(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** A save answers with the `ApiResult` for the page's toast; the profile and the lists refetch and the logo is dropped (it may have changed). */
export function useUpdateParishProfile() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ParishProfileUpdateInput): Promise<ApiResult<null>> => parishProfileService.update(input),
    onSuccess: () => {
      client.removeQueries({ queryKey: parishProfileKeys.logo })
      void client.invalidateQueries({ queryKey: parishProfileKeys.all })
    },
  })
}
