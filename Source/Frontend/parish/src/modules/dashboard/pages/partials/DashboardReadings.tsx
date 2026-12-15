import { errorMessage } from '@app/api/unwrapEnvelope'
import { Text } from '@app/components/layout'
import { Icon, Skeleton } from '@app/components/ui'
import { InlineEmpty, PortalSection, ReadingList } from '@app/components/portal'
import { BookOpen } from '@app/components/icons/fontAwesome'
import { CardLink } from '@app/components/workspace'
import type { DashboardLiturgyDay } from '../../types/Dashboard.types'
import { readingLines } from '../../utils/dashboardContentUtils'
import { DASHBOARD_CONTENT_PATHS } from '../../validators/Dashboard.validator'

interface DashboardReadingsProps {
  /** Today's row of the liturgy calendar; undefined when the calendar has none. */
  day?: DashboardLiturgyDay
  isLoading: boolean
  error: unknown
}

/**
 * Today's Mass readings for a build without the Catholic Content feed: a subsection of the Today in the Church card with clean reading rows in Mass order (first reading, responsorial psalm, second reading, gospel acclamation) from the same row as
 * the Gospel. A reading the day does not have is left out, never shown as a blank; View Calendar opens the Liturgy Calendar. Loading shows a skeleton, a failure or a day without readings one friendly line. Shown only to a role whose menu holds the Liturgy
 * Calendar page (the card decides).
 */
export function DashboardReadings({ day, isLoading, error }: DashboardReadingsProps) {
  //#region Render
  const lines = day ? readingLines(day) : []
  const link = <CardLink id="lnkDashboardReadingsViewAll" to={DASHBOARD_CONTENT_PATHS.liturgy} arrow primary description="View the liturgy calendar">View Calendar</CardLink>
  if (isLoading) return <PortalSection id="blockDashboardReadings" title="Today's Mass Readings"><Skeleton height="lg" /></PortalSection>
  if (error) return <PortalSection id="blockDashboardReadings" title="Today's Mass Readings"><Text tone="danger">{errorMessage(error)}</Text></PortalSection>
  if (lines.length === 0) return <PortalSection id="blockDashboardReadings" title="Today's Mass Readings" actions={link}><InlineEmpty id="txtDashboardReadingsEmpty" icon={<Icon as={BookOpen} size="sm" />}>The liturgy calendar lists no readings for today.</InlineEmpty></PortalSection>
  return (
    <PortalSection id="blockDashboardReadings" title="Today's Mass Readings" actions={link}>
      <ReadingList id="listDashboardReadings" items={lines.map((line) => ({ id: line.id, label: line.label, reference: line.value }))} />
    </PortalSection>
  )
  //#endregion
}
