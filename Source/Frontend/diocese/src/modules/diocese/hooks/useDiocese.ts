import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { dioceseService } from '@app/services/dioceseService'
import type { DioceseInput } from '@app/types/diocese'

/** Query keys of the diocese module. */
export const dioceseKeys = {
  all: ['diocese'] as const,
  profile: ['diocese', 'profile'] as const,
  options: ['diocese', 'options'] as const,
}

export const useDioceseProfile = () => useQuery({ queryKey: dioceseKeys.profile, queryFn: () => dioceseService.get(), select: (result) => result.data })

export const useDioceseOptions = () => useQuery({ queryKey: dioceseKeys.options, queryFn: () => dioceseService.options(), select: (result) => result.data })

/** A save answers with the `ApiResult` so the page can show the API's message. */
export function useUpdateDiocese() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: DioceseInput) => dioceseService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: dioceseKeys.profile }),
  })
}
