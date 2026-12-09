import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Avatar, Button, Modal, Skeleton } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { SubSection } from '@app/components/workspace'
import { toUsDate } from '@app/utilities/dateFormat'
import { richTextToParagraphs } from '@app/utilities/richText'
import { useDashboardPastorMessage } from '../../hooks/useDashboardContent'
import { pastorPreview } from '../../utils/dashboardUtils'
import { DASHBOARD_CONTENT_PATHS, DASHBOARD_LIMITS } from '../../validators/Dashboard.validator'

const TITLE = 'Message from the Pastor'

interface DashboardPastorMessageProps {
  /** The pastor's name from the parish header; blank while that is not loaded. */
  pastorName?: string | null
}

/**
 * The pastor's message in the spiritual panel, set like an editorial note: the pastor's initials, name and the date it was last saved, then a short preview and Read More for the full text in a dialog.
 * Only the saved message is shown: the page keeps one plain-text message with no title, status or photograph, so nothing else is invented (an initials avatar stands in for the photograph, which the
 * parish record does not carry). A role without the Pastor Message page does not call the API; a role with it and no saved message sees one muted line, not an empty box. The block is read-only on the Member dashboard: it has no write, edit or publish control (the Pastor Message page is where staff write).
 */
export function DashboardPastorMessage({ pastorName }: DashboardPastorMessageProps) {
  //#region Hooks
  const access = useFeatureAccess(DASHBOARD_CONTENT_PATHS.pastorMessage)
  const message = useDashboardPastorMessage(access.canRead)
  //#endregion

  //#region States
  const [open, setOpen] = useState(false)
  //#endregion

  //#region Render
  if (!access.canRead) return null
  if (message.isLoading) return <SubSection id="blockDashboardPastor" title={TITLE}><Skeleton height="md" /><Skeleton height="lg" /></SubSection>
  if (message.error) return <SubSection id="blockDashboardPastor" title={TITLE}><Text tone="danger">{errorMessage(message.error)}</Text></SubSection>
  const text = message.data?.message ?? ''
  if (text.trim() === '') {
    return (
      <SubSection id="blockDashboardPastor" title={TITLE}>
        <Text id="txtDashboardPastorEmpty" tone="muted">No message from the pastor has been saved yet.</Text>
      </SubSection>
    )
  }
  const { preview, hasMore } = pastorPreview(text, DASHBOARD_LIMITS.pastorPreview)
  const changed = toUsDate(message.data?.changedAt)

  return (
    <SubSection id="blockDashboardPastor" title={TITLE}>
      <Row gap={3} align="start">
        <Avatar name={pastorName ?? 'Parish Priest'} size="md" />
        <Stack gap={1}>
          <Text id="txtDashboardPastorMessageName" weight="semibold">{pastorName ? `${pastorName}, Parish Priest` : 'Parish Priest'}</Text>
          <Text id="txtDashboardPastorMessagePreview" tone="muted">{preview}</Text>
          <Row gap={3} wrap>
            <Show when={hasMore}>
              <Button id="btnDashboardPastorReadMore" variant="secondary" size="xs" onClick={() => { setOpen(true) }}>Read More</Button>
            </Show>
            <Show when={changed !== ''}>
              <Text id="txtDashboardPastorMessageDate" tone="subtle" size="xs">{`Updated ${changed}`}</Text>
            </Show>
          </Row>
        </Stack>
      </Row>
      <Modal id="dlgDashboardPastorMessage" open={open} onClose={() => { setOpen(false) }} title={TITLE} size="lg" footer={<Button id="btnDashboardPastorClose" variant="outline" onClick={() => { setOpen(false) }}>Close</Button>}>
        <Stack gap={3}>
          {richTextToParagraphs(text).map((paragraph, index) => <Text key={`${String(index)}${paragraph}`}>{paragraph}</Text>)}
        </Stack>
      </Modal>
    </SubSection>
  )
  //#endregion
}
