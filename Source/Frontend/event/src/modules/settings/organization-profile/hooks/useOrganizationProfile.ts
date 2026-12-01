import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { organizationProfileService } from '../services/organizationProfileService'
import type { OrganizationProfileInput } from '../types/OrganizationProfile.types'

/** Query keys of the organization profile module: one place, so a save invalidates exactly what it changed. */
export const organizationProfileKeys = {
  profile: ['organization-profile', 'profile'] as const,
  options: (countryId: number | undefined) => ['organization-profile', 'options', countryId ?? 0] as const,
}

/** The profile of the parish, read from the API every time the page opens (never from a cache, so the form always shows what is stored). */
export const useOrganizationProfile = () =>
  useQuery({ queryKey: organizationProfileKeys.profile, queryFn: () => organizationProfileService.get(), select: (result) => result.data, gcTime: 0, refetchOnWindowFocus: false })

/** The countries and the states of the chosen country; while the states of a new country load, the previous lists stay (`isPlaceholderData`). */
export const useOrganizationProfileOptions = (countryId: number | undefined) =>
  useQuery({
    queryKey: organizationProfileKeys.options(countryId),
    queryFn: () => organizationProfileService.options(countryId),
    select: (result) => result.data,
    placeholderData: keepPreviousData,
    refetchOnWindowFocus: false,
  })

/** A save answers with the `ApiResult` for the page's toast; the profile refetches. */
export function useSaveOrganizationProfile() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: OrganizationProfileInput): Promise<ApiResult<null>> => organizationProfileService.save(input),
    onSuccess: () => client.invalidateQueries({ queryKey: organizationProfileKeys.profile }),
  })
}
