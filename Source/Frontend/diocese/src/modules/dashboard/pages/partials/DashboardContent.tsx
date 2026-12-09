import { Show } from '@app/components/layout'
import { CatholicContentWidget, catholicContentWidgetEnabled } from '@app/components/integrations'
import { CardCell, CardGrid } from '@app/components/workspace'
import type { Dashboard } from '../../types/Dashboard.types'
import type { DashboardActions } from '../../hooks/useDashboardActions'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useDashboardTimeZone } from '../../hooks/useDashboard'
import { useDashboardInstitutionsCard } from '../../hooks/useDashboardInstitutionsCard'
import { useDashboardSchoolsCard } from '../../hooks/useDashboardSchoolsCard'
import { toAnnouncementRows, toBirthdayRows, toClergySegments, toCommunityMetrics, toCongregationStats, toJubileeRows, toSetupSteps } from '../../utils/dashboardUtils'
import { DashboardAnnouncements } from './DashboardAnnouncements'
import { DashboardBirthdays } from './DashboardBirthdays'
import { DashboardBishopMessageCard } from './DashboardBishopMessageCard'
import { DashboardClergy } from './DashboardClergy'
import { DashboardCommunity } from './DashboardCommunity'
import { DashboardCongregations } from './DashboardCongregations'
import { DashboardInstitutionsCard } from './DashboardInstitutionsCard'
import { DashboardJubilees } from './DashboardJubilees'
import { DashboardKpis } from './DashboardKpis'
import { DashboardSchoolsCard } from './DashboardSchoolsCard'
import { DashboardSetupStepper } from './DashboardSetupStepper'

export interface DashboardContentProps {
  data: Dashboard
  actions: DashboardActions
}

/**
 * The loaded dashboard as a grid of separate cards: the four count cards, the Saint of the Day of Catholic Content (full width, only in a build with the widget key), the setup card (only while a step is open), Clergy And Religious beside the Bishop's Message,
 * Community And Operations beside the Schools card (Community takes the row when there is no Schools card), the Religious Congregations card, the Institutions card (only for a role that may read the Institution Report, IN4) and the three Diocese Life cards side by side. Every card is as
 * tall as its own content. The create shortcuts are the Add New menu of the heading and the buttons inside the cards.
 */
export function DashboardContent({ data, actions }: DashboardContentProps) {
  //#region Hooks
  const schoolsCard = useDashboardSchoolsCard()
  const institutionsCard = useDashboardInstitutionsCard()
  const bishopMessageAccess = useFeatureAccess('/bishop-message')
  const timeZone = useDashboardTimeZone(bishopMessageAccess.canRead)
  //#endregion

  //#region Render
  const steps = toSetupSteps(data.counts)
  const setupOpen = steps.some((step) => !step.done)
  return (
    <CardGrid>
      <DashboardKpis counts={data.counts} actions={actions} />
      <Show when={catholicContentWidgetEnabled}>
        <CardCell span="12">
          <CatholicContentWidget id="widgetSaintOfTheDay" sections={['saint']} layout="compact" showDate={false} />
        </CardCell>
      </Show>
      <Show when={setupOpen}>
        <DashboardSetupStepper steps={steps} canAdd={actions.canAddVicariate || actions.canAddInstitute || actions.all.length > 0} />
      </Show>
      <DashboardClergy segments={toClergySegments(data.counts)} addPastor={actions.all.find((action) => action.key === 'pastor')} />
      <DashboardBishopMessageCard message={data.bishopMessage} canPost={actions.canWriteBishopMessage} timeZoneId={timeZone.data} />
      <DashboardCommunity metrics={toCommunityMetrics(data.counts)} wide={!schoolsCard.visible} />
      <Show when={schoolsCard.visible}>
        <DashboardSchoolsCard schools={schoolsCard.schools} />
      </Show>
      <DashboardCongregations stats={toCongregationStats(data.counts)} />
      <Show when={institutionsCard.visible}>
        <DashboardInstitutionsCard institutions={institutionsCard.institutions} />
      </Show>
      <DashboardBirthdays rows={toBirthdayRows(data.birthdays)} canSeePeople={data.canSeePeople} />
      <DashboardJubilees rows={toJubileeRows(data.jubilees)} canSeePeople={data.canSeePeople} />
      <DashboardAnnouncements rows={toAnnouncementRows(data.announcements)} canCreate={actions.canWriteAnnouncement} />
    </CardGrid>
  )
  //#endregion
}