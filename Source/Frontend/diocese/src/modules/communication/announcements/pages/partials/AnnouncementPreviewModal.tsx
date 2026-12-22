import { CalendarDays, Users, X } from '@app/components/icons/fontAwesome'
import { Badge, Button, Icon, IconFact, Modal, RecordHero, RecordSection, RichTextView } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'

export interface AnnouncementPreviewModalProps {
  open: boolean
  title: string
  content: string
  dateFrom: string
  dateTo: string
  /** The names of the chosen audiences ("All, Parish"). */
  audiences: string
  onClose: () => void
}

/** The announcement as readers will see it, from the values in the form (nothing is saved): the date tile, Post To, the title, the dates and the formatted text. */
export function AnnouncementPreviewModal({ open, title, content, dateFrom, dateTo, audiences, onClose }: AnnouncementPreviewModalProps) {
  //#region Render
  return (
    <Modal
      id="dlgAnnouncementPreview"
      open={open}
      onClose={onClose}
      title="Announcement Preview"
      description="How the announcement will look once it is posted. Nothing is saved."
      size="lg"
      footer={<Button id="btnCloseAnnouncementPreview" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>}
    >
      <RecordHero
        id="cardAnnouncementPreview"
        date={dateFrom}
        badges={audiences === '' ? undefined : <Badge tone="primary">{audiences}</Badge>}
        title={title.trim() === '' ? 'Announcement Title' : title}
        facts={
          <>
            <IconFact id="txtPreviewDateFrom" icon={CalendarDays} label="Date From" value={formatDate(dateFrom)} />
            <IconFact id="txtPreviewDateTo" icon={CalendarDays} label="Date To" value={dateTo === '' ? 'No End Date' : formatDate(dateTo)} />
            <IconFact id="txtPreviewPostTo" icon={Users} label="Post To" value={audiences} />
          </>
        }
      >
        <RecordSection id="sectionAnnouncementPreviewText" title="Announcement">
          <RichTextView id="txtPreviewContent" value={content} />
        </RecordSection>
      </RecordHero>
    </Modal>
  )
  //#endregion
}
