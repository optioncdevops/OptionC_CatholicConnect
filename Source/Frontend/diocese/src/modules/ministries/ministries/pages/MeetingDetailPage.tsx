import { useCallback, useMemo } from 'react'
import { ArrowLeft, Download, Printer } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Fact, Grid, PageHeader, PagePanel, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, PrintableDocument, SecondaryCard } from '@app/components/ui'
import { useBrandingLogo } from '@app/hooks/useBranding'
import { useSession } from '@app/stores/sessionStore'
import { formatDate, formatDateTime, formatNowDateTime } from '@app/utilities/dateFormat'
import { downloadBlob } from '@app/utilities/downloadFile'
import { formatFileSize } from '@app/utilities/fileSize'
import { useDownloadMeetingAttachment, useMeeting } from '../hooks/useMeetings'
import type { MeetingActionItem, MeetingAttachment } from '../types/Meeting.types'
import type { ActivityLocationState } from '../utils/activityUtils'
import { MEETING_TITLE, meetingStateFromLocation } from '../utils/meetingUtils'

/**
 * The read-only details of one meeting (legacy `view-mom-details` and its PDF print): the facts, the action items and the attachments. Q9 of the Diocese phases decided that the
 * print is the browser's print view of this page, so the Print button prints the minutes as a letterhead document (facts, action items, attachments with no Download column) and the app's menu, header and controls are left out.
 */
function MeetingDetail({ target }: { target: ActivityLocationState }) {
  //#region Hooks
  const { owner, ownerId, id } = target
  const navigate = useNavigate()
  const user = useSession((state) => state.user)
  const logo = useBrandingLogo()
  const meeting = useMeeting(owner, id)
  const { mutate: downloadFile, isPending: isDownloading } = useDownloadMeetingAttachment(owner, id ?? 0)
  //#endregion

  //#region Handlers
  const goBack = () => { void navigate(owner.editPath, { state: { id: ownerId, tab: 'meetings' } }) }

  const handleDownload = useCallback((attachment: MeetingAttachment) => {
    downloadFile(attachment.id, {
      onSuccess: (file) => { downloadBlob(file, attachment.originalFileName) },
      onError: (e) => { notify.failure(MEETING_TITLE, e) },
    })
  }, [downloadFile])
  //#endregion

  //#region Columns
  const itemColumns = useMemo<ColumnDef<MeetingActionItem>[]>(() => [
    { id: 'item', header: 'Action Item', accessorKey: 'item' },
    { id: 'responsibleName', header: 'Responsible Person', accessorKey: 'responsibleName' },
    { id: 'deadline', header: 'Deadline', accessorFn: (row) => formatDate(row.deadline) },
  ], [])

  const fileColumns = useMemo<ColumnDef<MeetingAttachment>[]>(() => [
    { id: 'originalFileName', header: 'File', accessorKey: 'originalFileName' },
    { id: 'sizeBytes', header: 'Size', accessorFn: (attachment) => formatFileSize(attachment.sizeBytes), meta: { align: 'right' } },
    actionsColumn<MeetingAttachment>((attachment) => [
      { key: 'download', id: 'menuItemDownloadAttachment', label: 'Download', icon: <Icon as={Download} />, onSelect: () => { handleDownload(attachment) } },
    ]),
  ], [handleDownload])
  //#endregion

  //#region Render
  if (meeting.isLoading) return <PageSpinner />
  if (meeting.error || !meeting.data) return <Alert tone="danger" title={MEETING_TITLE}>{errorMessage(meeting.error)}</Alert>
  const data = meeting.data

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={MEETING_TITLE}
        actions={(
          <>
            <Button id="btnBackMeeting" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={goBack}>Back</Button>
            <Button id="btnPrintMeeting" variant="primary" startIcon={<Icon as={Printer} />} onClick={() => { window.print() }}>Print</Button>
          </>
        )}
      />
      <PagePanel>
        <SecondaryCard title={data.name}>
          <Grid cols={2}>
            <Fact id="txtMeetingMinistry" label="Body" value={data.ministryName} />
            <Fact id="txtMeetingVenue" label="Venue" value={data.venue} />
            <Fact id="txtMeetingStart" label="Start" value={formatDateTime(data.startsAt)} />
            <Fact id="txtMeetingEnd" label="End" value={formatDateTime(data.endsAt)} />
            <Fact id="txtMeetingAttendees" label="Attendees" value={String(data.attendees)} />
            <Fact id="txtMeetingAgenda" label="Agenda" value={data.agenda} multiline />
            <Fact id="txtMeetingProceedings" label="Proceedings" value={data.proceedings} multiline />
            <Fact id="txtMeetingRemarks" label="Remarks" value={data.remarks} multiline />
          </Grid>
        </SecondaryCard>
        <SecondaryCard title="Action Items">
          <DataTable level="secondary" id="tblMeetingActionItems" columns={itemColumns} data={data.actionItems} getRowId={(row) => String(row.rowNo)} searchable={false} columnMenu={false} emptyTitle="No Action Items Added" />
        </SecondaryCard>
        <SecondaryCard title="Attachments">
          <DataTable level="secondary" id="tblMeetingAttachments" columns={fileColumns} data={data.attachments} getRowId={(attachment) => String(attachment.id)} loading={isDownloading} searchable={false} columnMenu={false} emptyTitle="No Attachments Added" />
        </SecondaryCard>
      </PagePanel>
      <PrintableDocument
        id="docMeetingMinutes"
        printOnly
        title={data.name}
        letterhead={[user?.parishName ?? user?.dioceseName, MEETING_TITLE]}
        logoSrc={logo}
        logoAlt={user?.dioceseName}
        fields={[
          { id: 'txtPrintMeetingMinistry', label: 'Body', value: data.ministryName },
          { id: 'txtPrintMeetingVenue', label: 'Venue', value: data.venue },
          { id: 'txtPrintMeetingStart', label: 'Start', value: formatDateTime(data.startsAt) },
          { id: 'txtPrintMeetingEnd', label: 'End', value: formatDateTime(data.endsAt) },
          { id: 'txtPrintMeetingAttendees', label: 'Attendees', value: String(data.attendees) },
          { id: 'txtPrintMeetingAgenda', label: 'Agenda', value: data.agenda, wide: true },
          { id: 'txtPrintMeetingProceedings', label: 'Proceedings', value: data.proceedings, wide: true },
          { id: 'txtPrintMeetingRemarks', label: 'Remarks', value: data.remarks, wide: true },
        ]}
        tables={[
          { id: 'tblPrintMeetingActionItems', title: 'Action Items', headers: ['Action Item', 'Responsible Person', 'Deadline'], rows: data.actionItems.map((item) => [item.item, item.responsibleName, formatDate(item.deadline)]), emptyText: 'No Action Items Added' },
          { id: 'tblPrintMeetingAttachments', title: 'Attachments', headers: ['File', 'Size'], rows: data.attachments.map((file) => [file.originalFileName, formatFileSize(file.sizeBytes)]), emptyText: 'No Attachments Added' },
        ]}
        issued={`Printed On ${formatNowDateTime()}${user?.name ? ` By ${user.name}` : ''}`}
      />
    </Stack>
  )
  //#endregion
}

/** The detail screen of a meeting (`/view-meeting`): the ministry and the id come in `location.state`; without them the screen returns to the dashboard. */
export default function MeetingDetailPage() {
  const target = meetingStateFromLocation(useLocation().state)
  if (!target || target.id === undefined) return <Navigate to="/" replace />
  return <MeetingDetail key={`${target.owner.key}-${String(target.id)}`} target={target} />
}
