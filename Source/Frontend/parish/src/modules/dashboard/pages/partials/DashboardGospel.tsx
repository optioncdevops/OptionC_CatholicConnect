import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal, Skeleton } from '@app/components/ui'
import { InlineEmpty, PortalSection, TextAction } from '@app/components/portal'
import { BookOpenText } from '@app/components/icons/fontAwesome'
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
 * Today's Gospel for a build without the Catholic Content feed: a subsection of the Today in the Church card with the Gospel field of today's row of the liturgy calendar (whatever the calendar holds, a reference or a text), a short
 * preview and Read Full Gospel, which opens the whole day. Nothing is written here: no title, no scripture. While the calendar loads it shows a skeleton, when it fails or the row has no Gospel one friendly line. Shown only to a
 * role whose menu holds the Liturgy Calendar page (the card decides).
 */
export function DashboardGospel({ day, isLoading, error }: DashboardGospelProps) {
  //#region States
  const [open, setOpen] = useState(false)
  //#endregion

  //#region Render
  const gospel = gospelText(day)
  if (isLoading) return <PortalSection id="blockDashboardGospel" title="Today's Gospel"><Skeleton height="lg" /></PortalSection>
  if (error) return <PortalSection id="blockDashboardGospel" title="Today's Gospel"><Text tone="danger">{errorMessage(error)}</Text></PortalSection>
  if (!day || gospel === '') return <PortalSection id="blockDashboardGospel" title="Today's Gospel"><InlineEmpty id="txtDashboardGospelEmpty" icon={<Icon as={BookOpenText} size="sm" />}>The liturgy calendar lists no Gospel for today.</InlineEmpty></PortalSection>
  const lines = fullReadingLines(day)

  return (
    <PortalSection id="blockDashboardGospel" title="Today's Gospel" description={day.title}>
      <Text id="txtDashboardGospel" size="md">{shortenText(gospel, DASHBOARD_LIMITS.gospelPreview)}</Text>
      <TextAction id="btnDashboardGospelReadFull" onClick={() => { setOpen(true) }}>Read Full Gospel</TextAction>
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
    </PortalSection>
  )
  //#endregion
}
