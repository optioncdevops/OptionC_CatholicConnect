import { useQuery } from '@tanstack/react-query'
import { lookupService } from '../services/lookupService'

/** Query keys of the country and state lists. */
export const lookupKeys = {
  countries: ['lookups', 'countries'] as const,
  states: (countryId: number) => ['lookups', 'states', countryId] as const,
}

const ONE_DAY_MS = 24 * 60 * 60_000

/** The countries of the Country select: a small list that rarely changes, so it is fetched once and kept. */
export const useCountries = () =>
  useQuery({ queryKey: lookupKeys.countries, queryFn: () => lookupService.countries(), select: (result) => result.data, staleTime: ONE_DAY_MS })

/** The states of a country, fetched when the country changes and only when the country has states. */
export const useStates = (countryId: number, enabled: boolean) =>
  useQuery({ queryKey: lookupKeys.states(countryId), queryFn: () => lookupService.states(countryId), select: (result) => result.data, enabled: enabled && countryId > 0, staleTime: ONE_DAY_MS })
