import { Icon } from '@app/components/ui'
import { DateTile } from '@app/components/portal'
import { Megaphone } from '@app/components/icons/fontAwesome'
import type { RowListItem } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { joinFilled, shortenText } from '@app/utilities/valueConvert'
import { useDashboardAnnouncements } from '../../hooks/useDashboardContent'
import { dateTileParts, usDate } from '../../utils/dashboardContentUtils'
import { DASHBOARD_CONTENT_PATHS, DASHBOARD_LIMITS } from '../../validators/Dashboard.validator'
import { DashboardFeedCard } from './DashboardFeedCard'

/**
 * The one Announcements section of the dashboard: the newest current announcements the caller may see (the grid of the Announcements page; the stored procedure applies the parish, the audience and the dates from the signed-in user, the
 * browser sends none of them), each as a date tile, the title, the source (Diocese when the diocese sent it to the parish, else Parish), the date and a short preview. View All opens that page. The dashboard used to show this same list twice, once
 * from this request and once from the `GetDashboard` response (same procedure, same rows); only this one is kept. A role without the Announcements page sees nothing here (no protected request is made); with none to show it says so in one friendly line.
 */
export function DashboardAnnouncements() {
  //#region Hooks
  const access = useFeatureAccess(DASHBOARD_CONTENT_PATHS.announcements)
  const { rows, texts, isLoading, error } = useDashboardAnnouncements(access.canRead)
  //#endregion

  //#region Render
  if (!access.canRead) return null
  const items: RowListItem[] = rows.map((row, index) => {
    const tile = dateTileParts(row.dateFrom)
    return {
      id: String(row.id),
      primary: row.title,
      secondary: joinFilled([row.isDiocese === true ? 'Diocese' : 'Parish', usDate(row.dateFrom), shortenText(texts[index], DASHBOARD_LIMITS.announcementPreview)], ' · '),
      leading: <DateTile month={tile.month} day={tile.day} />,
    }
  })
  return <DashboardFeedCard id="cardDashboardAnnouncements" title="Announcements" icon={<Icon as={Megaphone} size="md" />} viewAllPath={DASHBOARD_CONTENT_PATHS.announcements} isLoading={isLoading} error={error} items={items} emptyText="You're all caught up with announcements." />
  //#endregion
}
