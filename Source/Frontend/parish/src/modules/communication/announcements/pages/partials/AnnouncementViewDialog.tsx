import { X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { FormActions } from '@app/components/formControls'
import { Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, Modal, RichTextView, Skeleton } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useAnnouncement } from '../../hooks/useAnnouncements'

export interface AnnouncementViewDialogProps {
  id: number
  pageTitle: string
  onClose: () => void
}

/** The announcement read only (legacy `AnnouncementDetails`): the title, the dates, the audience, the author and the text. */
export function AnnouncementViewDialog({ id, pageTitle, onClose }: AnnouncementViewDialogProps) {
  //#region Hooks
  const announcement = useAnnouncement(id)
  //#endregion

  //#region Render
  const data = announcement.data
  return (
    <Modal id="dlgViewAnnouncement" open onClose={onClose} title={data?.title ?? 'Announcement'}>
      <Stack gap={4}>
        {announcement.isLoading ? <Skeleton /> : null}
        {announcement.error ? <Alert tone="danger" title={pageTitle}>{errorMessage(announcement.error)}</Alert> : null}
        {data
          ? (
              <Stack gap={3}>
                <Text id="txtAnnouncementDates" tone="muted">{`${formatDate(data.dateFrom)} - ${formatDate(data.dateTo)}`}</Text>
                <Text id="txtAnnouncementPostTo" tone="muted">{`${data.isDiocese ? 'Diocese, ' : ''}Post To: ${data.audiences.map((audience) => audience.name).join(', ') || '-'}`}</Text>
                <Text id="txtAnnouncementAuthor" tone="muted">{`Posted By: ${data.authorName ?? '-'}`}</Text>
                <RichTextView id="txtAnnouncementContent" value={data.content} />
              </Stack>
            )
          : null}
        <FormActions variant="inline">
          <Button startIcon={<Icon as={X} />} id="btnCloseAnnouncement" variant="outline" onClick={onClose}>Cancel</Button>
        </FormActions>
      </Stack>
    </Modal>
  )
  //#endregion
}