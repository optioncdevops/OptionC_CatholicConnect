import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { reportSettingService } from '../services/reportSettingService'
import type { CertificateTemplateInput, CustomCertificateTemplateInput } from '../types/ReportSetting.types'

/** Query keys of the Report Settings module. */
export const reportSettingKeys = {
  all: ['report-settings'] as const,
  templates: ['report-settings', 'templates'] as const,
  image: (id: number) => ['report-settings', 'image', id] as const,
}

/** The certificate templates with the parish's choice. */
export const useCertificateTemplates = () =>
  useQuery({ queryKey: reportSettingKeys.templates, queryFn: () => reportSettingService.templates(), select: (result) => result.data })

/** The preview image of a template, only when it has one; the tile turns it into an object URL. An image never changes, so it is kept while the page lives. */
export const useCertificateTemplateImage = (id: number, hasImage: boolean) =>
  useQuery({ queryKey: reportSettingKeys.image(id), queryFn: () => reportSettingService.image(id), enabled: hasImage, staleTime: Infinity, retry: false })

/** A choice answers with the `ApiResult` for the page's toast; the list refetches so every tab shows the stored choice. */
export function useSaveCertificateTemplate() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CertificateTemplateInput): Promise<ApiResult<null>> => reportSettingService.saveTemplate(input),
    onSuccess: () => client.invalidateQueries({ queryKey: reportSettingKeys.templates }),
  })
}

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the list refetches. */
export function useAddCustomTemplate() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CustomCertificateTemplateInput): Promise<ApiResult<number>> => reportSettingService.addTemplate(input),
    onSuccess: () => client.invalidateQueries({ queryKey: reportSettingKeys.templates }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the list refetches and the image of the template is dropped. */
export function useDeleteCustomTemplate() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => reportSettingService.removeTemplate(id),
    onSuccess: (_, id) => {
      client.removeQueries({ queryKey: reportSettingKeys.image(id) })
      void client.invalidateQueries({ queryKey: reportSettingKeys.templates })
    },
  })
}
