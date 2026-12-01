import { useMemo } from 'react'
import { ArrowLeft, FileDown } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, PrimaryCard, Icon, PageSpinner, PrintableDocument } from '@app/components/ui'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { saveFile } from '@app/utilities/fileDownload'
import { formatFileSize } from '@app/utilities/fileSize'
import { useMyMinistryAttachmentFile, useMyMinistryMeeting } from '../hooks/useMyMinistries'
import type { MyMinistryAttachment } from '../types/MyMinistry.types'
import { myMinistryStateFrom } from '../utils/myMinistryUtils'

const PAGE_TITLE = 'Minutes Of Meeting'

/** One meeting of one of the user's ministries, read only (`/ministry-group-meeting`, the ministry and the meeting in `location.state`). */
export default function MyMinistryMeetingPage() {
  const { state } = useLocation()
  const route = myMinistryStateFrom(state)
  if (route?.meetingId === undefined) return <Navigate to="/ministry-groups" replace />
  return <MyMinistryMeetingView key={`${String(route.ministryId)}-${String(route.meetingId)}`} ministryId={route.ministryId} meetingId={route.meetingId} />
}

/**
 * The minutes laid out for paper (the shared `PrintableDocument`: the ministry, the meeting, the agenda, the proceedings, the action items and the remarks)
 * and, outside the printed sheet, the attachments to download (legacy View of the minutes grid of the Groups detail).
 */
function MyMinistryMeetingView({ ministryId, meetingId }: { ministryId: number; meetingId: number }) {
  //#region Hooks
  const navigate = useNavigate()
  const meeting = useMyMinistryMeeting(ministryId, meetingId)
  const { mutate: openFile } = useMyMinistryAttachmentFile(ministryId)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MyMinistryAttachment>[]>(() => [
    { id: 'originalFileName', header: 'File Name', accessorKey: 'originalFileName', enableSorting: false },
    { id: 'sizeBytes', header: 'Size', accessorFn: (row) => formatFileSize(row.sizeBytes), enableSorting: false },
    actionsColumn<MyMinistryAttachment>((row) => [
      {
        key: 'open', id: 'menuItemOpenGroupAttachment', label: 'Download', icon: <Icon as={FileDown} />, onSelect: () => {
          openFile({ meetingId, id: row.id }, { onSuccess: (file) => { saveFile(file, row.originalFileName) }, onError: (e) => { notify.failure(PAGE_TITLE, e) } })
        },
      },
    ]),
  ], [openFile, meetingId])
  //#endregion

  //#region Render
  if (meeting.isLoading) return <PageSpinner />
  if (meeting.error || !meeting.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(meeting.error)}</Alert>

  const data = meeting.data
  return (
    <Stack gap={6}>
      <PrintableDocument
        id="docGroupMinutesOfMeeting"
        printButtonId="btnPrintGroupMeeting"
        actions={<Button id="btnBackToGroup" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/ministry-group', { state: { ministryId } }) }}>Back</Button>}
        title={PAGE_TITLE}
        letterhead={[data.ministryName]}
        fields={[
          { id: 'txtGroupMeetingName', label: 'Meeting Name', value: data.name },
          { id: 'txtGroupMeetingVenue', label: 'Venue', value: data.venue },
          { id: 'txtGroupMeetingStartsAt', label: 'Start Date And Time', value: formatDateTime(data.startsAt) },
          { id: 'txtGroupMeetingEndsAt', label: 'End Date And Time', value: formatDateTime(data.endsAt) },
          { id: 'txtGroupMeetingAttendees', label: 'Attendees', value: data.attendees },
          { id: 'txtGroupMeetingAgenda', label: 'Agenda', value: data.agenda },
          { id: 'txtGroupMeetingProceedings', label: 'Proceedings', value: data.proceedings },
          ...data.actionItems.map((item) => ({
            id: `txtGroupMeetingActionItem${String(item.rowNo)}`,
            label: `Action Item ${String(item.rowNo)}`,
            value: `${item.item} (${item.responsibleName ?? '-'}, ${formatDate(item.deadline)})`,
          })),
        ]}
        notes={data.remarks}
        notesLabel="Remarks"
      />
      <Show when={data.attachments.length > 0}>
        <PrimaryCard title="Attachments">
          <DataTable level="secondary" id="tblGroupMeetingAttachments" columns={columns} data={data.attachments} getRowId={(row) => String(row.id)} searchable={false} columnMenu={false} emptyTitle="No Attachments" />
        </PrimaryCard>
      </Show>
    </Stack>
  )
  //#endregion
}
