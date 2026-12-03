import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { reportSettingService } from '../services/reportSettingService'
import type { CertificateTemplate, CertificateTemplateCreated, CertificateTemplateCreateInput, CertificateTemplateInput, CertificateTemplateUpdateInput } from '../types/ReportSetting.types'

/** Query keys of the Report Settings module. */
export const reportSettingKeys = {
  all: ['report-settings'] as const,
  templates: ['report-settings', 'templates'] as const,
  /** The banner of one template; the change time is part of the key, so a new banner (the list refetched) is fetched again. */
  banner: (id: number, modifiedAt: string | null) => ['report-settings', 'banner', id, modifiedAt] as const,
}

/** The banner file of a parish template (only when the list says it has one); the tile turns it into an object URL. */
export const useCertificateTemplateBanner = (template: CertificateTemplate) =>
  useQuery({
    queryKey: reportSettingKeys.banner(template.id, template.modifiedAt),
    queryFn: () => reportSettingService.banner(template.id),
    enabled: template.isCustom && template.hasBanner,
    retry: false,
    staleTime: Infinity,
  })

/** A banner upload answers with the `ApiResult` for the page's toast; the list refetches (HasBanner and the change time, so the tile loads the new image). */
export function useUploadCertificateBanner() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, banner }: { id: number; banner: File }): Promise<ApiResult<null>> => reportSettingService.uploadBanner(id, banner),
    onSuccess: () => client.invalidateQueries({ queryKey: reportSettingKeys.templates }),
  })
}

/** A banner removal answers with the `ApiResult` for the page's toast; the list refetches and the tile shows the placeholder again. */
export function useRemoveCertificateBanner() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => reportSettingService.removeBanner(id),
    onSuccess: () => client.invalidateQueries({ queryKey: reportSettingKeys.templates }),
  })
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
