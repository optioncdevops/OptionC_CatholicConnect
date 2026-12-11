import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { institutionProfileService } from '../services/institutionProfileService'
import type { InstitutionProfileInput } from '../types/InstitutionProfile.types'

/** Query keys of the Institution Profile module: one place, so a save refetches the profile and drops the logo. */
export const institutionProfileKeys = {
  all: ['institution-profile'] as const,
  detail: ['institution-profile', 'detail'] as const,
  options: ['institution-profile', 'options'] as const,
  logo: ['institution-profile', 'logo'] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** The institution of the session with its owner fields and supporting parishes. */
export const useInstitutionProfile = () =>
  useQuery({ queryKey: institutionProfileKeys.detail, queryFn: () => institutionProfileService.get(), select: (result) => result.data })

/** The country and state lists of the form: read once and kept. */
export const useInstitutionProfileOptions = () =>
  useQuery({ queryKey: institutionProfileKeys.options, queryFn: () => institutionProfileService.options(), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** The logo file (only when the profile says there is one); the page turns it into an object URL. */
export const useInstitutionLogo = (hasLogo: boolean | undefined) =>
  useQuery({ queryKey: institutionProfileKeys.logo, queryFn: () => institutionProfileService.logo(), enabled: hasLogo === true, retry: false })

/** A save answers with the `ApiResult` for the page's toast; the profile refetches and the logo is dropped (it may have changed). */
export function useUpdateInstitutionProfile() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: InstitutionProfileInput): Promise<ApiResult<null>> => institutionProfileService.update(input),
    onSuccess: () => {
      client.removeQueries({ queryKey: institutionProfileKeys.logo })
      void client.invalidateQueries({ queryKey: institutionProfileKeys.detail })
    },
  })
}
