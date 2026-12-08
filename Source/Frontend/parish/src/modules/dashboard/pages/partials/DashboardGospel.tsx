import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Row, Stack, Text } from '@app/components/layout'
import { Button, Modal, Skeleton } from '@app/components/ui'
import { shortenText } from '@app/utilities/valueConvert'
import type { DashboardLiturgyDay } from '../../types/Dashboard.types'
import { fullReadingLines, gospelText } from '../../utils/dashboardContentUtils'
import { DASHBOARD_LIMITS } from '../../validators/Dashboard.validator'

interface DashboardGospelProps {
  /** Today's row of the liturgy calendar (the one source of the Gospel and of the Mass readings, so the two never disagree); undefined when the calendar has none. */
  day?: DashboardLiturgyDay
  isLoading: boolean
  error: unknown
}

/**
 * Today's Gospel: the Gospel field of today's row of the liturgy calendar (whatever the calendar holds, a reference or a text), a short preview and Read Full Gospel, which opens the whole day. Nothing
 * is written here: no title, no scripture. While the calendar loads it shows a skeleton, when it fails or the row has no Gospel one short muted line, never an empty box. Shown only to a role whose
 * menu holds the Liturgy Calendar page (the panel decides).
 */
export function DashboardGospel({ day, isLoading, error }: DashboardGospelProps) {
  //#region States
  const [open, setOpen] = useState(false)
  //#endregion

  //#region Render
  const gospel = gospelText(day)
  const heading = <Text weight="semibold">Today&apos;s Gospel</Text>
  if (isLoading) return <Stack gap={2} id="blockDashboardGospel">{heading}<Skeleton height="lg" /></Stack>
  if (error) return <Stack gap={1} id="blockDashboardGospel">{heading}<Text tone="danger">{errorMessage(error)}</Text></Stack>
  if (!day || gospel === '') return <Stack gap={1} id="blockDashboardGospel">{heading}<Text id="txtDashboardGospelEmpty" tone="muted">The liturgy calendar lists no Gospel for today.</Text></Stack>
  const preview = shortenText(gospel, DASHBOARD_LIMITS.gospelPreview)
  const lines = fullReadingLines(day)

  return (
    <Stack as="section" id="blockDashboardGospel" aria-label="Today's gospel" gap={2}>
      {heading}
      <Text id="txtDashboardGospel" size="md">{preview}</Text>
      <Row gap={3} wrap>
        <Button id="btnDashboardGospelReadFull" variant="secondary" size="xs" onClick={() => { setOpen(true) }}>Read Full Gospel</Button>
        <Text tone="muted" size="xs">{day.title}</Text>
      </Row>
      <Modal id="dlgDashboardGospel" open={open} onClose={() => { setOpen(false) }} title={day.title} size="lg" footer={<Button id="btnDashboardGospelClose" variant="outline" onClick={() => { setOpen(false) }}>Close</Button>}>
        <Stack gap={3}>
          {lines.map((line) => (
            <Stack key={line.id} gap={0}>
              <Text tone="muted" size="xs" weight="semibold">{line.label}</Text>
              <Text id={`txtDashboardDay${line.id}`}>{line.value}</Text>
            </Stack>
          ))}
        </Stack>
      </Modal>
    </Stack>
  )
  //#endregion
}
