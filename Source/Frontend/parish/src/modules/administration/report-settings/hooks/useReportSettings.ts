import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { reportSettingService } from '../services/reportSettingService'
import type { CertificateTemplateInput } from '../types/ReportSetting.types'

/** Query keys of the Report Settings module. */
export const reportSettingKeys = {
  all: ['report-settings'] as const,
  templates: ['report-settings', 'templates'] as const,
}

/** The certificate templates with the parish's choice. They never refetch on focus: a card may hold an unsaved choice. */
export const useCertificateTemplates = () =>
  useQuery({ queryKey: reportSettingKeys.templates, queryFn: () => reportSettingService.templates(), select: (result) => result.data, refetchOnWindowFocus: false })

/** A save answers with the `ApiResult` for the page's toast; the list refetches so every card shows the stored choice. */
export function useSaveCertificateTemplate() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CertificateTemplateInput): Promise<ApiResult<null>> => reportSettingService.saveTemplate(input),
    onSuccess: () => client.invalidateQueries({ queryKey: reportSettingKeys.templates }),
  })
}
