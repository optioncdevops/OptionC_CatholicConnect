import { ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useDashboardBanner } from '../../hooks/useDashboard'
import type { DashboardBanner } from '../../types/Dashboard.types'

interface DashboardBannerTileProps {
  banner: DashboardBanner
}

/** One banner of the parish on the dashboard: the image read with the Dashboard right (`Dashboard/GetDashboardBanner`) and its uploaded name. */
export function DashboardBannerTile({ banner }: DashboardBannerTileProps) {
  //#region Hooks
  const image = useDashboardBanner(banner.id)
  const url = useObjectUrl(image.data)
  //#endregion

  //#region Render
  return <ImagePreview id={`imgDashboardBanner${String(banner.id)}`} src={url} alt={banner.originalFileName} loading={image.isLoading} aspect="banner" />
  //#endregion
}
