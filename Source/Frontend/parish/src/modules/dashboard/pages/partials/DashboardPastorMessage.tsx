import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Avatar, Button, Modal, Skeleton } from '@app/components/ui'
import { CardLink } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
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
 * parish record does not carry). A role without the Pastor Message page does not call the API; a role with it and no saved message sees one muted line, not an empty box.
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
  if (message.isLoading) return <Stack id="blockDashboardPastor" gap={2}><Skeleton height="md" /><Skeleton height="lg" /></Stack>
  if (message.error) return <Stack gap={1} id="blockDashboardPastor"><Text weight="semibold">{TITLE}</Text><Text tone="danger">{errorMessage(message.error)}</Text></Stack>
  const text = message.data?.message ?? ''
  if (text.trim() === '') {
    return (
      <Stack as="section" id="blockDashboardPastor" aria-label={TITLE} gap={1}>
        <Text weight="semibold">{TITLE}</Text>
        <Text id="txtDashboardPastorEmpty" tone="muted">No message from the pastor has been saved yet.</Text>
        <Show when={access.canWrite}>
          <CardLink id="lnkDashboardPastorWrite" to={DASHBOARD_CONTENT_PATHS.pastorMessage} arrow>Write A Message</CardLink>
        </Show>
      </Stack>
    )
  }
  const { preview, hasMore } = pastorPreview(text, DASHBOARD_LIMITS.pastorPreview)
  const changed = toUsDate(message.data?.changedAt)

  return (
    <Stack as="section" id="blockDashboardPastor" aria-label={TITLE} gap={2}>
      <Text weight="semibold">{TITLE}</Text>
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
    </Stack>
  )
  //#endregion
}
