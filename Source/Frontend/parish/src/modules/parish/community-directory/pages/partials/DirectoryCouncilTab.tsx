import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Grid, Stack } from '@app/components/layout'
import { Alert, Badge, ContactCard, EmptyState, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { CalendarDays, MapPin } from '@app/components/icons/fontAwesome'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useCommunityDirectoryCouncils, useCommunityDirectoryMeetings } from '../../hooks/useCommunityDirectory'
import type { CommunityDirectoryCouncilMember } from '../../types/CommunityDirectory.types'
import { COMMUNITY_DIRECTORY_PAGE_TITLE, termText } from '../../utils/communityDirectoryUtils'
import DirectoryMessageButton from './DirectoryMessageButton'

/** Parish Council tab: one card per active council with its members (member, role, term, a Message button for a member who can sign in), then the next and the last meetings. */
export default function DirectoryCouncilTab() {
  //#region Hooks
  const councils = useCommunityDirectoryCouncils()
  const meetings = useCommunityDirectoryMeetings()
  //#endregion

  //#region Columns
  const memberColumns = useMemo<ColumnDef<CommunityDirectoryCouncilMember>[]>(() => [
    { id: 'name', header: 'Member', accessorFn: (member) => member.name ?? '' },
    { id: 'role', header: 'Role', accessorFn: (member) => member.roleName ?? '' },
    { id: 'term', header: 'Term', accessorFn: (member) => termText(member), enableSorting: false },
    {
      id: 'message',
      header: 'Message',
      enableSorting: false,
      cell: ({ row }) => <DirectoryMessageButton id={`ibtnMessageCouncilMember${String(row.original.id)}`} userId={row.original.messageUserId} name={row.original.name ?? ''} />,
    },
  ], [])
  //#endregion

  //#region Render
  const error = councils.error ?? meetings.error
  if (error) return <Alert tone="danger" title={COMMUNITY_DIRECTORY_PAGE_TITLE}>{errorMessage(error)}</Alert>
  if (councils.isLoading || meetings.isLoading) return <Skeleton height="lg" />

  const councilList = councils.data ?? []
  const meetingList = meetings.data ?? []
  return (
    <Stack gap={6}>
      {councilList.length === 0 ? (
        <EmptyState title="No Councils Found" description="This parish has no active council yet." compact />
      ) : (
        councilList.map((council) => (
          <PrimaryCard key={council.id} id={`cardCouncil${String(council.id)}`} title={council.name} description={council.description ?? undefined} flush>
            <DataTable
              id={`tblCouncil${String(council.id)}`}
              columns={memberColumns}
              data={council.members}
              getRowId={(member) => String(member.id)}
              exportFileName={`council-${String(council.id)}`}
              emptyTitle="No Members Listed"
              embedded
            />
          </PrimaryCard>
        ))
      )}
      <PrimaryCard id="cardDirectoryMeetings" title="Meetings">
        {meetingList.length === 0 ? (
          <EmptyState title="No Meetings Listed" compact />
        ) : (
          <Grid cols={3}>
            {meetingList.map((meeting) => (
              <ContactCard
                key={meeting.id}
                id={`cardMeeting${String(meeting.id)}`}
                title={meeting.name}
                icon={<Icon as={CalendarDays} />}
                iconTone={meeting.isUpcoming ? 'primary' : 'gold'}
                badge={<Badge tone={meeting.isUpcoming ? 'success' : 'neutral'}>{meeting.isUpcoming ? 'Upcoming' : 'Past'}</Badge>}
                subtitle={meeting.councilName}
                lines={[
                  { id: `txtMeetingDate${String(meeting.id)}`, icon: <Icon as={CalendarDays} />, text: formatDateTime(meeting.startsAt) },
                  ...(meeting.venue ? [{ id: `txtMeetingVenue${String(meeting.id)}`, icon: <Icon as={MapPin} />, text: meeting.venue }] : []),
                ]}
              />
            ))}
          </Grid>
        )}
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
