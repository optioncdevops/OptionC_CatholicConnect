import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { parishSettingService } from '../services/parishSettingService'
import type { ParishSettingInput } from '../types/GeneralSetting.types'

/** Query keys of the General Settings module: one place, so a save invalidates the settings and a banner change the banners. */
export const generalSettingKeys = {
  all: ['general-settings'] as const,
  setting: ['general-settings', 'setting'] as const,
  banner: (id: number) => ['general-settings', 'banner', id] as const,
}

/** The settings and banners of the parish. They never refetch on focus: the form holds unsaved values that a refetch must not replace. */
export const useParishSetting = () =>
  useQuery({ queryKey: generalSettingKeys.setting, queryFn: () => parishSettingService.get(), select: (result) => result.data, refetchOnWindowFocus: false })

/** The image file of one banner; the tile turns it into an object URL. A banner never changes, so it is kept while the page lives. */
export const useBannerImage = (id: number) =>
  useQuery({ queryKey: generalSettingKeys.banner(id), queryFn: () => parishSettingService.banner(id), staleTime: Infinity, retry: false })

/** A save answers with the `ApiResult` for the page's toast; the settings refetch. */
export function useSaveParishSetting() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ParishSettingInput): Promise<ApiResult<null>> => parishSettingService.save(input),
    onSuccess: () => client.invalidateQueries({ queryKey: generalSettingKeys.setting }),
  })
}

/** An upload answers with the `ApiResult` (and the new id) for the page's toast; the settings (with the banners) refetch. */
export function useUploadBanner() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (image: File): Promise<ApiResult<number>> => parishSettingService.uploadBanner(image),
    onSuccess: () => client.invalidateQueries({ queryKey: generalSettingKeys.setting }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the settings refetch and the image of the banner is dropped. */
export function useDeleteBanner() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => parishSettingService.removeBanner(id),
    onSuccess: (_, id) => {
      client.removeQueries({ queryKey: generalSettingKeys.banner(id) })
      void client.invalidateQueries({ queryKey: generalSettingKeys.setting })
    },
  })
}
