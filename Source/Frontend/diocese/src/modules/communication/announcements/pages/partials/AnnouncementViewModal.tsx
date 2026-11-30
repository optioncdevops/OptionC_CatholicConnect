import { X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useAnnouncement } from '../../hooks/useAnnouncements'
import { ANNOUNCEMENT_TITLE } from '../../utils/announcementUtils'

interface AnnouncementViewModalProps {
  /** The announcement to show, or `null` while the dialog is closed. */
  id: number | null
  onClose: () => void
}

/** A read-only view of one announcement: the audiences, the title, the dates and the text. The text is plain text and is shown as text (line breaks kept), never as HTML. */
export function AnnouncementViewModal({ id, onClose }: AnnouncementViewModalProps) {
  //#region Hooks
  const announcement = useAnnouncement(id ?? undefined)
  //#endregion

  //#region Render
  const data = announcement.data
  return (
    <Modal
      id="dlgViewAnnouncement"
      open={id !== null}
      onClose={onClose}
      title="Announcement Details"
      size="lg"
      footer={<Button id="btnCloseAnnouncement" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>}
    >
      <Show when={announcement.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={announcement.error}>
        <Alert tone="danger" title={ANNOUNCEMENT_TITLE}>{errorMessage(announcement.error)}</Alert>
      </Show>
      <Show when={data}>
        <Stack gap={4}>
          <Fact id="txtViewAnnouncementPostTo" label="Post To" value={joinFilled((data?.audiences ?? []).map((audience) => audience.name))} />
          <Fact id="txtViewAnnouncementTitle" label="Announcement Title" value={data?.title} />
          <Grid cols={2}>
            <Fact id="txtViewAnnouncementDateFrom" label="Date From" value={formatDate(data?.dateFrom)} />
            <Fact id="txtViewAnnouncementDateTo" label="Date To" value={formatDate(data?.dateTo)} />
          </Grid>
          <Fact id="txtViewAnnouncementContent" label="Announcement" value={data?.content} multiline />
        </Stack>
      </Show>
    </Modal>
  )
  //#endregion
}
