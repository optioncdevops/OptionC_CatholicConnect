import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { registrationService } from '../services/registrationService'
import type { RegistrationApproveInput, RegistrationLinkInput, RegistrationQuery, RegistrationRejectInput } from '../types/Registration.types'

/** Query keys of the online registrations: one place, so a decision refreshes the grids, the detail and the families. The list key holds the whole query. */
export const registrationKeys = {
  all: ['registrations'] as const,
  list: (query: RegistrationQuery) => ['registrations', 'list', query] as const,
  detail: (id: number) => ['registrations', 'detail', id] as const,
  link: ['registrations', 'link'] as const,
  families: (query: PageQuery) => ['registrations', 'families', query] as const,
}

/** One page of a grid; the previous rows stay on screen while the next page loads. */
export const useRegistrations = (query: RegistrationQuery) =>
  useQuery({ queryKey: registrationKeys.list(query), queryFn: () => registrationService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One registration with its people (not asked without an id). */
export const useRegistration = (id: number | undefined) =>
  useQuery({ queryKey: registrationKeys.detail(id ?? 0), queryFn: () => registrationService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined })

/** The registration key of the parish. */
export const useRegistrationLink = () =>
  useQuery({ queryKey: registrationKeys.link, queryFn: registrationService.link, select: (result) => result.data })

/** One page of the families for the family a registered member joins (asked only while the picker is shown). */
export const useRegistrationFamilies = (query: PageQuery, enabled: boolean) =>
  useQuery({ queryKey: registrationKeys.families(query), queryFn: () => registrationService.searchFamilies(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** Every decision answers with the `ApiResult` for the toast and refreshes the registrations, the families and the members (an approval creates them). */
function useRegistrationMutation<TInput, TResult>(action: (input: TInput) => Promise<ApiResult<TResult>>) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: action,
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: registrationKeys.all })
      void client.invalidateQueries({ queryKey: ['families'] })
      void client.invalidateQueries({ queryKey: ['members'] })
    },
  })
}

/** Approves a registration. */
export const useApproveRegistration = () => useRegistrationMutation((input: RegistrationApproveInput) => registrationService.approve(input))

/** Rejects a registration. */
export const useRejectRegistration = () => useRegistrationMutation((input: RegistrationRejectInput) => registrationService.reject(input))

/** Saves the Enable Registration Link switch (every toggle) and refreshes the link, so the switch shows what the API stored. */
export const useSetRegistrationLink = () => {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: RegistrationLinkInput) => registrationService.setLink(input),
    onSettled: () => client.invalidateQueries({ queryKey: registrationKeys.link }),
  })
}
