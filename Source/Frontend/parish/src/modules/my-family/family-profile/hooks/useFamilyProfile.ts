import { useQuery } from '@tanstack/react-query'
import { familyProfileService } from '../services/familyProfileService'

/** Query keys of the Family Profile module. */
export const familyProfileKeys = {
  all: ['family-profile'] as const,
  own: ['family-profile', 'own'] as const,
}

/** The signed-in member's own family with its members. */
export const useFamilyProfile = () =>
  useQuery({ queryKey: familyProfileKeys.own, queryFn: () => familyProfileService.get(), select: (result) => result.data })
