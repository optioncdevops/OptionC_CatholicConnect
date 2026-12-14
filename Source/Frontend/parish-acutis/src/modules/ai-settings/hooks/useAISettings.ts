import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { aiSettingService } from '../services/aiSettingService'
import type { AISettingUpdateInput } from '../types/AISetting.types'

/** Query keys of the AI settings module: one place, so a mutation invalidates exactly what it changed. */
export const aiSettingKeys = {
  all: ['ai-settings'] as const,
  list: () => ['ai-settings', 'list'] as const,
}

/** Every setting with its current value, default and override flag. */
export const useAISettingList = () =>
  useQuery({ queryKey: aiSettingKeys.list(), queryFn: () => aiSettingService.list(), select: (result) => result.data })

/** A save answers with the `ApiResult` for the page's toast; the list refetches. */
export function useUpdateAISettings() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AISettingUpdateInput): Promise<ApiResult<null>> => aiSettingService.update(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiSettingKeys.all }) },
  })
}

/** A reset of one setting answers with the `ApiResult` for the page's toast; the list refetches. */
export function useResetAISetting() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (code: string): Promise<ApiResult<null>> => aiSettingService.reset(code),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiSettingKeys.all }) },
  })
}

/** A reset of every setting answers with the `ApiResult` for the page's toast; the list refetches. */
export function useResetAISettingList() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (): Promise<ApiResult<null>> => aiSettingService.resetAll(),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiSettingKeys.all }) },
  })
}
