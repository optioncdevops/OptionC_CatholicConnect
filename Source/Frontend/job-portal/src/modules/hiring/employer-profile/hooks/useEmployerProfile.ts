import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { employerProfileService } from '../services/employerProfileService'
import type { EmployerProfileInput } from '../types/EmployerProfile.types'

/** Query keys of the Employer Profile module. */
export const employerProfileKeys = {
  all: ['employer-profile'] as const,
  profile: ['employer-profile', 'profile'] as const,
  logo: ['employer-profile', 'logo'] as const,
}

const useRefresh = () => {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: employerProfileKeys.all })
}

/** The employer profile of the poster's unit, read every time the page opens. */
export const useEmployerProfile = () =>
  useQuery({ queryKey: employerProfileKeys.profile, queryFn: employerProfileService.get, select: (result) => result.data, gcTime: 0 })

/** The logo as a `Blob` (only when the unit has one). */
export const useEmployerLogo = (enabled: boolean) =>
  useQuery({ queryKey: employerProfileKeys.logo, queryFn: employerProfileService.logo, enabled })

export function useSaveEmployerProfile() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: EmployerProfileInput): Promise<ApiResult<unknown>> => employerProfileService.save(input), onSuccess: refresh })
}

export function useUploadEmployerLogo() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (file: File): Promise<ApiResult<unknown>> => employerProfileService.uploadLogo(file), onSuccess: refresh })
}

export function useRemoveEmployerLogo() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (): Promise<ApiResult<unknown>> => employerProfileService.removeLogo(), onSuccess: refresh })
}
