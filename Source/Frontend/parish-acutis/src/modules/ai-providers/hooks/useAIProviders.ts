import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { aiProviderService } from '../services/aiProviderService'
import type { AIModelCreateInput, AIModelUpdateInput, AIProviderAddInput, AIProviderUpdateInput, AITokenWeightInput } from '../types/AIProvider.types'

/** Query keys of the AI providers module: one place, so a mutation invalidates exactly what it changed. */
export const aiProviderKeys = {
  all: ['ai-providers'] as const,
  providers: ['ai-providers', 'providers'] as const,
  models: (providerId: number | undefined) => ['ai-providers', 'models', providerId ?? 0] as const,
  weights: ['ai-providers', 'weights'] as const,
}

/** The providers of the catalog (a short list). */
export const useAIProviderCatalog = () =>
  useQuery({ queryKey: aiProviderKeys.providers, queryFn: () => aiProviderService.providers(), select: (result) => result.data })

/** The models of one provider, or of every provider when none is given (a bounded list). */
export const useAIModels = (providerId: number | undefined) =>
  useQuery({ queryKey: aiProviderKeys.models(providerId), queryFn: () => aiProviderService.models(providerId), select: (result) => result.data })

/** The token weights: the default row and the models that have their own (a bounded list). */
export const useAITokenWeights = () =>
  useQuery({ queryKey: aiProviderKeys.weights, queryFn: () => aiProviderService.weights(), select: (result) => result.data })

/** A provider add answers with the `ApiResult` (and the new id) for the page's toast; every list refetches. */
export function useAddAIProvider() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AIProviderAddInput): Promise<ApiResult<number>> => aiProviderService.addProvider(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiProviderKeys.all }) },
  })
}

/** A provider update answers with the `ApiResult` for the page's toast; every list refetches (the model lists show the provider name). */
export function useUpdateAIProvider() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AIProviderUpdateInput): Promise<ApiResult<null>> => aiProviderService.updateProvider(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiProviderKeys.all }) },
  })
}

/** A model add answers with the `ApiResult` (and the new id) for the page's toast; every list refetches (the provider list counts models). */
export function useCreateAIModel() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AIModelCreateInput): Promise<ApiResult<number>> => aiProviderService.createModel(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiProviderKeys.all }) },
  })
}

/** A model update answers with the `ApiResult` for the page's toast; every list refetches. */
export function useUpdateAIModel() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AIModelUpdateInput): Promise<ApiResult<null>> => aiProviderService.updateModel(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiProviderKeys.all }) },
  })
}

/** A weight save answers with the `ApiResult` for the page's toast; the weights refetch. */
export function useSaveAITokenWeight() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AITokenWeightInput): Promise<ApiResult<null>> => aiProviderService.saveWeight(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiProviderKeys.weights }) },
  })
}
