import { useMemo } from 'react'
import { ArrowLeft, ExternalLink } from 'lucide-react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Heading, PageHeader, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { useMyLiveStreams } from '../hooks/useParticipantLiveStreams'
import type { MyLiveStream } from '../types/ParticipantLiveStream.types'
import { toMyLiveStreamsState } from '../utils/participantLiveStreamUtils'

const PAGE_TITLE = 'My Live Streams'

/**
 * My Live Streams (`/my-live-streams`): the live streams of the event of one Confirmed booking (a bounded list of at most 50, so the table runs on the
 * client), with the meeting id and passcode. Join opens the meeting link in a new tab; the booking travels in the router state (rule F-22).
 */
export default function MyLiveStreamsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const streamsState = toMyLiveStreamsState(location.state)
  const streams = useMyLiveStreams(streamsState?.bookingId ?? 0)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MyLiveStream>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'description', header: 'Description', accessorFn: (row) => row.description ?? '', enableSorting: false },
    { id: 'startsAt', header: 'Starts', accessorFn: (row) => formatDateTime(row.startsAt) },
    { id: 'endsAt', header: 'Ends', accessorFn: (row) => formatDateTime(row.endsAt) },
    { id: 'meetingId', header: 'Meeting Id', accessorFn: (row) => row.meetingId ?? '', enableSorting: false },
    { id: 'passcode', header: 'Passcode', accessorFn: (row) => row.passcode ?? '', enableSorting: false },
    actionsColumn<MyLiveStream>((row) => [
      { key: 'join', id: 'menuItemJoinMyLiveStream', label: 'Join', icon: <Icon as={ExternalLink} />, onSelect: () => { openInNewTab(row.joinUrl) } },
    ]),
  ], [])
  //#endregion

  //#region Render
  if (!streamsState) return <Navigate to="/my-events" replace />
  if (streams.isLoading) return <PageSpinner />
  if (streams.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(streams.error)}</Alert>
  if (!streams.data) return <PageSpinner />
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnBackToMyEvents" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/my-events') }}>Back To My Events</Button>}
      />
      <Heading id="txtMyLiveStreamsEventName" level={3}>{streams.data.eventName}</Heading>
      <Text id="txtMyLiveStreamsTimeZone" tone="muted">{`Times are in the time zone of the event: ${streams.data.timeZoneId}.`}</Text>
      <DataTable
        id="tblMyLiveStreams"
        columns={columns}
        data={streams.data.items}
        getRowId={(row) => String(row.id)}
        searchable={false}
        columnMenu={false}
        emptyTitle="No Live Streams Yet"
        emptyDescription="The live streams of this event appear here once the organizer adds them."
      />
    </Stack>
  )
  //#endregion
}
