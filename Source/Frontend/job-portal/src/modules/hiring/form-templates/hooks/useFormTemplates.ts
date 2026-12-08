import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { formTemplateService } from '../services/formTemplateService'
import type { FormTemplateInput, FormTemplateUpdateInput } from '../types/FormTemplate.types'

/** Query keys of the form-templates module; the list key holds the whole query. */
export const formTemplateKeys = {
  all: ['form-templates'] as const,
  list: (query: PageQuery) => ['form-templates', 'list', query] as const,
  detail: (id: number) => ['form-templates', 'detail', id] as const,
}

const useRefresh = () => {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: formTemplateKeys.all })
}

/** One page of Form Templates; the previous rows stay on screen while the next page loads. Read again on every open (Save As Template of a job adds rows). */
export const useFormTemplateList = (query: PageQuery) =>
  useQuery({ queryKey: formTemplateKeys.list(query), queryFn: () => formTemplateService.list(query), select: (result) => result.data, placeholderData: keepPreviousData, refetchOnMount: 'always' })

/** One template, read every time the form opens. */
export const useFormTemplate = (id: number | undefined) =>
  useQuery({ queryKey: formTemplateKeys.detail(id ?? 0), queryFn: () => formTemplateService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

export function useCreateFormTemplate() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: FormTemplateInput): Promise<ApiResult<number | null>> => formTemplateService.create(input), onSuccess: refresh })
}

export function useUpdateFormTemplate() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: FormTemplateUpdateInput): Promise<ApiResult<number | null>> => formTemplateService.update(input), onSuccess: refresh })
}

export function useDeleteFormTemplate() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<number | null>> => formTemplateService.remove(id), onSuccess: refresh })
}
