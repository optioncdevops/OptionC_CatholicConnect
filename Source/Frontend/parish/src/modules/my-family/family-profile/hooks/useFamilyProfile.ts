import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { familyProfileService } from '../services/familyProfileService'
import type { FamilyProfileUpdateInput } from '../types/FamilyProfile.types'

/** Query keys of the Family Profile module. */
export const familyProfileKeys = {
  all: ['family-profile'] as const,
  own: ['family-profile', 'own'] as const,
  options: ['family-profile', 'options'] as const,
  photo: (memberId: number) => ['family-profile', 'photo', memberId] as const,
  sacramentStatus: ['family-profile', 'sacrament-status'] as const,
  household: ['family-profile', 'household'] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** The signed-in member's own family with its members. */
export const useFamilyProfile = () =>
  useQuery({ queryKey: familyProfileKeys.own, queryFn: () => familyProfileService.get(), select: (result) => result.data })

/** The countries and states of the Edit Family Info dialog: fetched when the dialog opens and kept. */
export const useFamilyProfileOptions = (enabled: boolean) =>
  useQuery({ queryKey: familyProfileKeys.options, queryFn: () => familyProfileService.options(), select: (result) => result.data, enabled, staleTime: FIVE_MINUTES_MS })

/** The photo of one member (only when the family says there is one); the row turns it into an object URL. */
export const useFamilyMemberPhoto = (memberId: number, hasPhoto: boolean) =>
  useQuery({ queryKey: familyProfileKeys.photo(memberId), queryFn: () => familyProfileService.memberPhoto(memberId), enabled: hasPhoto, retry: false, staleTime: FIVE_MINUTES_MS })

/** The sacrament status of the members the signed-in member may see. */
export const useFamilySacramentStatus = () =>
  useQuery({ queryKey: familyProfileKeys.sacramentStatus, queryFn: () => familyProfileService.sacramentStatus(), select: (result) => result.data })

/** The household of the member's family, or null when it belongs to none. */
export const useMyHouseholdSummary = () =>
  useQuery({ queryKey: familyProfileKeys.household, queryFn: () => familyProfileService.household(), select: (result) => result.data ?? null })

/** The Head of Family's update answers with the `ApiResult` for the page's toast; the family refetches. */
export function useUpdateFamilyProfile() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: FamilyProfileUpdateInput): Promise<ApiResult<null>> => familyProfileService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: familyProfileKeys.own }),
  })
}
