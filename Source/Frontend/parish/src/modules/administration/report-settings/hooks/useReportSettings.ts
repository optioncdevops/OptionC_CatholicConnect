import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { reportSettingService } from '../services/reportSettingService'
import type { CertificateTemplateCreated, CertificateTemplateCreateInput, CertificateTemplateInput, CertificateTemplateUpdateInput } from '../types/ReportSetting.types'

/** Query keys of the Report Settings module. */
export const reportSettingKeys = {
  all: ['report-settings'] as const,
  templates: ['report-settings', 'templates'] as const,
}

/** The certificate templates with the parish's choice. They never refetch on focus: a card may hold an unsaved choice. */
export const useCertificateTemplates = () =>
  useQuery({ queryKey: reportSettingKeys.templates, queryFn: () => reportSettingService.templates(), select: (result) => result.data, refetchOnWindowFocus: false })

/** Refetches the template list (after the designer saved a layout, so Last Modified is current). */
export function useRefreshCertificateTemplates() {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: reportSettingKeys.templates })
}

/** A save answers with the `ApiResult` for the page's toast; the list refetches so every card shows the stored choice. */
export function useSaveCertificateTemplate() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CertificateTemplateInput): Promise<ApiResult<null>> => reportSettingService.saveTemplate(input),
    onSuccess: () => client.invalidateQueries({ queryKey: reportSettingKeys.templates }),
  })
}

/** Creates a parish template (blank or a copy); the list refetches so the new template appears in its sacrament card and the template list. */
export function useCreateCertificateTemplate() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CertificateTemplateCreateInput): Promise<ApiResult<CertificateTemplateCreated>> => reportSettingService.createTemplate(input),
    onSuccess: () => client.invalidateQueries({ queryKey: reportSettingKeys.templates }),
  })
}

/** Renames a parish template; the list refetches. */
export function useUpdateCertificateTemplate() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CertificateTemplateUpdateInput): Promise<ApiResult<null>> => reportSettingService.updateTemplate(input),
    onSuccess: () => client.invalidateQueries({ queryKey: reportSettingKeys.templates }),
  })
}

/** Deletes a parish template; the list refetches (a sacrament that printed it shows its default again). */
export function useDeleteCertificateTemplate() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => reportSettingService.deleteTemplate(id),
    onSuccess: () => client.invalidateQueries({ queryKey: reportSettingKeys.templates }),
  })
}
