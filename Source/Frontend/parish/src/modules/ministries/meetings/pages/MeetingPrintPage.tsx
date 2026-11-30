import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Alert, Button, Icon, PageSpinner, PrintableDocument } from '@app/components/ui'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { useMeeting } from '../hooks/useMeetings'
import { meetingListState, meetingStateFrom } from '../utils/meetingUtils'

const PAGE_TITLE = 'Minutes Of Meeting'

/**
 * The minutes of one meeting laid out for paper (`/print-meeting`, the meeting in `location.state`; legacy "Export To PDF", the RDLC "MinutesOfMeeting"):
 * the ministry, the meeting, the agenda and the proceedings, each action item with its responsible person and deadline, the attachment names and the
 * remarks, printed by the browser (decision P29). The API reads the meeting with the right of the ministry page.
 */
export default function MeetingPrintPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const route = meetingStateFrom(state)
  const meeting = useMeeting(route?.kind ?? 'council', route?.id)
  //#endregion

  //#region Render
  if (!route || route.id === undefined) return <Navigate to="/councils" replace />
  if (meeting.isLoading) return <PageSpinner />
  if (meeting.error || !meeting.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(meeting.error)}</Alert>

  const data = meeting.data
  return (
    <PrintableDocument
      id="docMinutesOfMeeting"
      printButtonId="btnPrintMeeting"
      actions={<Button id="btnBackToMeetings" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/ministry-meetings', { state: meetingListState(route) }) }}>Back</Button>}
      title={PAGE_TITLE}
      letterhead={[data.ministryName]}
      fields={[
        { id: 'txtPrintMeetingName', label: 'Meeting Name', value: data.name },
        { id: 'txtPrintVenue', label: 'Venue', value: data.venue },
        { id: 'txtPrintStartsAt', label: 'Start Date And Time', value: formatDateTime(data.startsAt) },
        { id: 'txtPrintEndsAt', label: 'End Date And Time', value: formatDateTime(data.endsAt) },
        { id: 'txtPrintAttendees', label: 'Attendees', value: data.attendees },
        { id: 'txtPrintAttachments', label: 'Attachments', value: data.attachments.map((attachment) => attachment.originalFileName).join(', ') },
        { id: 'txtPrintAgenda', label: 'Agenda', value: data.agenda },
        { id: 'txtPrintProceedings', label: 'Proceedings', value: data.proceedings },
        ...data.actionItems.map((item) => ({
          id: `txtPrintActionItem${String(item.rowNo)}`,
          label: `Action Item ${String(item.rowNo)}`,
          value: `${item.item} (${item.responsibleName ?? '-'}, ${formatDate(item.deadline)})`,
        })),
      ]}
      notes={data.remarks}
      notesLabel="Remarks"
    />
  )
  //#endregion
}
