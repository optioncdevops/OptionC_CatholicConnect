import { errorMessage } from '@app/api/unwrapEnvelope'
import { Stack, Text } from '@app/components/layout'
import { Alert, Avatar, Badge, EmptyState, PrimaryCard, Skeleton } from '@app/components/ui'
import { RowList } from '@app/components/workspace'
import { useCommunityDirectoryCouncils, useCommunityDirectoryMeetings } from '../../hooks/useCommunityDirectory'
import { COMMUNITY_DIRECTORY_PAGE_TITLE, councilMemberDetail, meetingDayText, meetingDetailText, meetingMonthText } from '../../utils/communityDirectoryUtils'
import DirectoryMessageButton from './DirectoryMessageButton'

/**
 * Parish Council tab, as the design `directory.html`: one card per active council with a plain list of its members (name, role and term, a Message button for
 * a member who can sign in), then "Meetings" with a date tile per meeting (the next and the last ones; an upcoming one is marked).
 */
export default function DirectoryCouncilTab() {
  //#region Hooks
  const councils = useCommunityDirectoryCouncils()
  const meetings = useCommunityDirectoryMeetings()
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
          <PrimaryCard key={council.id} id={`cardCouncil${String(council.id)}`} title={council.name} description={council.description ?? undefined}>
            {council.members.length === 0 ? (
              <EmptyState title="No Members Listed" compact />
            ) : (
              <RowList
                id={`rowCouncil${String(council.id)}Members`}
                items={council.members.map((member) => ({
                  id: String(member.id),
                  primary: member.name ?? '-',
                  secondary: councilMemberDetail(member),
                  leading: <Avatar name={member.name ?? ''} size="sm" />,
                  action: <DirectoryMessageButton id={`ibtnMessageCouncilMember${String(member.id)}`} userId={member.messageUserId} name={member.name ?? ''} />,
                }))}
              />
            )}
          </PrimaryCard>
        ))
      )}
      <PrimaryCard id="cardDirectoryMeetings" title="Meetings">
        {meetingList.length === 0 ? (
          <EmptyState title="No Meetings Listed" compact />
        ) : (
          <RowList
            id="rowDirectoryMeetings"
            items={meetingList.map((meeting) => ({
              id: String(meeting.id),
              primary: meeting.councilName,
              secondary: meetingDetailText(meeting),
              leading: (
                <Stack gap={0}>
                  <Text size="xs" weight="semibold" tone="primary">{meetingMonthText(meeting.startsAt)}</Text>
                  <Text size="lg" weight="bold">{meetingDayText(meeting.startsAt)}</Text>
                </Stack>
              ),
              badge: meeting.isUpcoming ? <Badge tone="success">Upcoming</Badge> : undefined,
            }))}
          />
        )}
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
