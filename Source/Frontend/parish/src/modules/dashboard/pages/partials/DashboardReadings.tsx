import { errorMessage } from '@app/api/unwrapEnvelope'
import { Row, Stack, Text } from '@app/components/layout'
import { Skeleton } from '@app/components/ui'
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
 * Today's Mass readings as a compact list in Mass order (first reading, responsorial psalm, second reading, gospel acclamation), from the same row as the Gospel. A reading the day does not have is
 * left out, never shown as a blank; View All Readings opens the Liturgy Calendar. Loading shows a skeleton, a failure or a day without readings one short muted line. Shown only to a role whose menu
 * holds the Liturgy Calendar page (the panel decides), so the link needs no second check.
 */
export function DashboardReadings({ day, isLoading, error }: DashboardReadingsProps) {
  //#region Render
  const lines = day ? readingLines(day) : []
  const title = (
    <Row justify="between" wrap gap={2}>
      <Text weight="semibold">Today&apos;s Mass Readings</Text>
      <CardLink id="lnkDashboardReadingsViewAll" to={DASHBOARD_CONTENT_PATHS.liturgy} arrow description="View all readings">View All</CardLink>
    </Row>
  )
  if (isLoading) return <Stack gap={2} id="blockDashboardReadings">{title}<Skeleton height="lg" /></Stack>
  if (error) return <Stack gap={1} id="blockDashboardReadings">{title}<Text tone="danger">{errorMessage(error)}</Text></Stack>
  if (lines.length === 0) return <Stack gap={1} id="blockDashboardReadings">{title}<Text id="txtDashboardReadingsEmpty" tone="muted">The liturgy calendar lists no readings for today.</Text></Stack>

  return (
    <Stack as="section" id="blockDashboardReadings" aria-label="Today's mass readings" gap={2}>
      {title}
      <Stack gap={2}>
        {lines.map((line) => (
          <Stack key={line.id} gap={0}>
            <Text tone="muted" size="xs">{line.label}</Text>
            <Text id={`txtDashboardReading${line.id}`} weight="medium">{line.value}</Text>
          </Stack>
        ))}
      </Stack>
    </Stack>
  )
  //#endregion
}
