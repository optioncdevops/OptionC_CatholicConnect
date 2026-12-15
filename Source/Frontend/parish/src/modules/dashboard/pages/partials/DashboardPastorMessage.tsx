import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Avatar, Button, Icon, Modal, RichTextView, Skeleton } from '@app/components/ui'
import { InlineEmpty, PortalCard, TextAction } from '@app/components/portal'
import { MessageSquareText } from '@app/components/icons/fontAwesome'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { toUsDate } from '@app/utilities/dateFormat'
import { useDashboardPastorMessage } from '../../hooks/useDashboardContent'
import { pastorMessageParts, pastorPreview } from '../../utils/dashboardUtils'
import { DASHBOARD_CONTENT_PATHS, DASHBOARD_LIMITS } from '../../validators/Dashboard.validator'

const CARD_TITLE = 'Message from the Pastor'
const FALLBACK_TITLE = 'A Word from Your Pastor'

interface DashboardPastorMessageProps {
  /** The pastor's name from the parish header; blank while that is not loaded. */
  pastorName?: string | null
}

/**
 * The pastor's message as one compact card with the shared header: the pastor's avatar (initials stand in for a photograph, which the parish record does not carry), name and designation with the date the message was last saved at the right,
 * then the message title, a short preview and Read Message for the full text in a dialog. The saved message is rich text: the title is the heading it opens with (else a neutral one), the preview joins every line of it with a space so no two
 * words run together, and the dialog renders the whole message through the shared `RichTextView` (the API sanitised it before it was stored), so no raw tag is shown. A role without the Pastor Message page does not call the API; a role with
 * it and no saved message sees one friendly line. The card is read-only: the Pastor Message page is where staff write.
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
  const icon = <Icon as={MessageSquareText} size="md" />
  if (message.isLoading) return <PortalCard id="blockDashboardPastor" title={CARD_TITLE} icon={icon}><Stack gap={2}><Skeleton height="md" /><Skeleton height="md" /></Stack></PortalCard>
  if (message.error) return <PortalCard id="blockDashboardPastor" title={CARD_TITLE} icon={icon}><Text tone="danger">{errorMessage(message.error)}</Text></PortalCard>
  const text = message.data?.message ?? ''
  const { title, paragraphs } = pastorMessageParts(text, FALLBACK_TITLE)
  if (paragraphs.length === 0) return <PortalCard id="blockDashboardPastor" title={CARD_TITLE} icon={icon}><InlineEmpty id="txtDashboardPastorEmpty" icon={icon}>No message from the pastor has been shared yet.</InlineEmpty></PortalCard>
  const { preview, hasMore } = pastorPreview(paragraphs, DASHBOARD_LIMITS.pastorPreview)
  const changed = toUsDate(message.data?.changedAt)

  return (
    <>
      <PortalCard id="blockDashboardPastor" title={CARD_TITLE} icon={icon} actions={changed !== '' ? <Text id="txtDashboardPastorMessageDate" tone="muted" size="sm">{`Updated ${changed}`}</Text> : undefined}>
        <Stack gap={3}>
          <Row gap={3}>
            <Avatar name={pastorName ?? 'Parish Priest'} size="md" />
            <Stack gap={0}>
              <Text id="txtDashboardPastorMessageName" weight="semibold" size="md">{pastorName ?? 'Parish Priest'}</Text>
              <Text tone="muted" size="sm">Parish Priest</Text>
            </Stack>
          </Row>
          <Stack gap={1}>
            <Text id="txtDashboardPastorMessageTitle" size="lg" weight="semibold">{title}</Text>
            <Text id="txtDashboardPastorMessagePreview" size="md">{preview}</Text>
          </Stack>
          <Show when={hasMore}>
            <TextAction id="btnDashboardPastorReadMore" onClick={() => { setOpen(true) }}>Read More</TextAction>
          </Show>
        </Stack>
      </PortalCard>
      <Modal id="dlgDashboardPastorMessage" open={open} onClose={() => { setOpen(false) }} title={title} description={CARD_TITLE} size="lg" footer={<Button id="btnDashboardPastorClose" variant="outline" onClick={() => { setOpen(false) }}>Close</Button>}>
        <RichTextView id="txtDashboardPastorMessageFull" value={text} />
      </Modal>
    </>
  )
  //#endregion
}
