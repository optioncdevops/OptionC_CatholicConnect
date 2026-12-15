import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { reportSettingService } from '../services/reportSettingService'
import type { CertificateTemplate, CertificateTemplateCreated, CertificateTemplateCreateInput, CertificateTemplateForAllParishesInput, CertificateTemplateUpdateInput } from '../types/ReportSetting.types'
import { showsBanner } from '../utils/reportSettingUtils'

/** Query keys of the Report Settings module. */
export const reportSettingKeys = {
  all: ['report-settings'] as const,
  templates: ['report-settings', 'templates'] as const,
  /** The banner of one template; the change time is part of the key, so a new banner (the list refetched) is fetched again. */
  banner: (id: number, modifiedAt: string | null) => ['report-settings', 'banner', id, modifiedAt] as const,
}

/** The banner file of a diocese template (only when the list says it has one); the tile and the template dialog turn it into an object URL. */
export const useCertificateTemplateBanner = (template: CertificateTemplate | undefined) =>
  useQuery({
    queryKey: reportSettingKeys.banner(template?.id ?? 0, template?.modifiedAt ?? null),
    queryFn: () => reportSettingService.banner(template?.id ?? 0),
    enabled: template !== undefined && showsBanner(template),
    retry: false,
    staleTime: Infinity,
  })

/** The certificate templates of the diocese with the ones set for all parishes. They never refetch on focus. */
export const useCertificateTemplates = () =>
  useQuery({ queryKey: reportSettingKeys.templates, queryFn: () => reportSettingService.templates(), select: (result) => result.data, refetchOnWindowFocus: false })

/** Refetches the template list (after the designer saved a layout, so Last Modified is current). */
export function useRefreshCertificateTemplates() {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: reportSettingKeys.templates })
}

/** Sets a template for all the parishes of the diocese; answers the `ApiResult` for the page's toast; the list refetches (the badge moves). */
export function useSetCertificateTemplateForAllParishes() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CertificateTemplateForAllParishesInput): Promise<ApiResult<null>> => reportSettingService.setForAllParishes(input),
    onSuccess: () => client.invalidateQueries({ queryKey: reportSettingKeys.templates }),
  })
}

/** Stops setting a template for all the parishes; the list refetches. */
export function useClearCertificateTemplateForAllParishes() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => reportSettingService.clearForAllParishes(id),
    onSuccess: () => client.invalidateQueries({ queryKey: reportSettingKeys.templates }),
  })
}

/** Creates a diocese template (blank or a copy, with its banner); the list refetches so the new template appears in its sacrament card and the template list. */
export function useCreateCertificateTemplate() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CertificateTemplateCreateInput): Promise<ApiResult<CertificateTemplateCreated>> => reportSettingService.createTemplate(input),
    onSuccess: () => client.invalidateQueries({ queryKey: reportSettingKeys.templates }),
  })
}

/** Edits a diocese template (name, description, banner); the list refetches (HasBanner and the change time, so the tile loads the new image). */
export function useUpdateCertificateTemplate() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CertificateTemplateUpdateInput): Promise<ApiResult<null>> => reportSettingService.updateTemplate(input),
    onSuccess: () => client.invalidateQueries({ queryKey: reportSettingKeys.templates }),
  })
}

/** Deletes a diocese template; the list refetches (the parishes that printed it print their own choice, else the default, again). */
export function useDeleteCertificateTemplate() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => reportSettingService.deleteTemplate(id),
    onSuccess: () => client.invalidateQueries({ queryKey: reportSettingKeys.templates }),
  })
}
