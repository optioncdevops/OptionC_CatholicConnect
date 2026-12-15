import { useQuery } from '@tanstack/react-query'
import { myHouseholdService } from '../services/myHouseholdService'

/** Query keys of the My Household module. */
export const myHouseholdKeys = {
  all: ['my-household'] as const,
  summary: ['my-household', 'summary'] as const,
  families: ['my-household', 'families'] as const,
}

/** The household of the member's family, or null when it belongs to none. */
export const useMyHousehold = () =>
  useQuery({ queryKey: myHouseholdKeys.summary, queryFn: () => myHouseholdService.get(), select: (result) => result.data ?? null })

/** The families of the household and their members (the Head of Household only). */
export const useMyHouseholdFamilies = () =>
  useQuery({ queryKey: myHouseholdKeys.families, queryFn: () => myHouseholdService.families(), select: (result) => result.data })
