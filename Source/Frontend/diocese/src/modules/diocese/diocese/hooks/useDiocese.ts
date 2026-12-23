import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { dioceseService } from '../services/dioceseService'
import type { DioceseInput } from '../types/Diocese.types'

/** Query keys of the diocese module. */
export const dioceseKeys = {
  all: ['diocese'] as const,
  profile: ['diocese', 'profile'] as const,
  options: ['diocese', 'options'] as const,
  leadership: ['diocese', 'leadership'] as const,
}

export const useDioceseProfile = () => useQuery({ queryKey: dioceseKeys.profile, queryFn: () => dioceseService.get(), select: (result) => result.data })

export const useDioceseOptions = () => useQuery({ queryKey: dioceseKeys.options, queryFn: () => dioceseService.options(), select: (result) => result.data })

/** A save answers with the `ApiResult` so the page can show the API's message. */
export function useUpdateDiocese() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: DioceseInput): Promise<ApiResult<null>> => dioceseService.update(input),
    // Changing a holder changes the leadership history too.
    onSuccess: () => Promise.all([client.invalidateQueries({ queryKey: dioceseKeys.profile }), client.invalidateQueries({ queryKey: dioceseKeys.leadership })]),
  })
}
