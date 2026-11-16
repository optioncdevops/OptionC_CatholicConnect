import { useMutation, useQuery } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { publicRegistrationService } from '../services/publicRegistrationService'
import type { FamilyRegistrationInput, MemberRegistrationInput } from '../types/PublicRegistration.types'

/** Query keys of the public registration page. */
export const publicRegistrationKeys = {
  form: (key: string) => ['public-registration', 'form', key] as const,
}

/** The parish card and the lists of a registration key (not asked without a key; an unknown key is not retried). */
export const useRegistrationForm = (key: string) =>
  useQuery({ queryKey: publicRegistrationKeys.form(key), queryFn: () => publicRegistrationService.form(key), select: (result) => result.data, enabled: key !== '', retry: false })

/** Sends a family registration; answers the `ApiResult` for the toast. */
export const useRegisterFamily = () =>
  useMutation({ mutationFn: (input: FamilyRegistrationInput): Promise<ApiResult<null>> => publicRegistrationService.registerFamily(input) })

/** Sends a member registration; answers the `ApiResult` for the toast. */
export const useRegisterMember = () =>
  useMutation({ mutationFn: (input: MemberRegistrationInput): Promise<ApiResult<null>> => publicRegistrationService.registerMember(input) })
