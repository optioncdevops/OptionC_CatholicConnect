import type { RowListItem } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { shortenText } from '@app/utilities/valueConvert'
import { useDashboardAnnouncements } from '../../hooks/useDashboardContent'
import { DASHBOARD_CONTENT_PATHS, DASHBOARD_LIMITS } from '../../validators/Dashboard.validator'
import { DashboardBlock } from './DashboardBlock'

/**
 * The newest current parish announcements: the title and a short preview of the text of each (the grid of the Announcements page, the server applies who may see what), View All opens that page.
 * A role without the Announcements page sees nothing here (no protected request is made); with none to show the block says so in one muted line. The announcements carry no pinned flag, so none is shown.
 */
export function DashboardAnnouncements() {
  //#region Hooks
  const access = useFeatureAccess(DASHBOARD_CONTENT_PATHS.announcements)
  const { rows, texts, isLoading, error } = useDashboardAnnouncements(access.canRead)
  //#endregion

  //#region Render
  if (!access.canRead) return null
  const items: RowListItem[] = rows.map((row, index) => ({
    id: String(row.id),
    primary: row.title,
    secondary: shortenText(texts[index], DASHBOARD_LIMITS.announcementPreview),
  }))
  return <DashboardBlock id="blockDashboardAnnouncements" title="Parish Announcements" viewAllPath={DASHBOARD_CONTENT_PATHS.announcements} isLoading={isLoading} error={error} items={items} emptyText="No announcements right now." />
  //#endregion
}
