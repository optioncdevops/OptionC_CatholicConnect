import { useState } from 'react'
import { ArrowLeft, CalendarClock, NotebookPen, Pencil, Users } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, SecondaryCard, Icon, PageSpinner, ButtonNavbar } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useMinistryGroup } from '../hooks/useMinistryGroups'
import { MINISTRY_GROUP_PATHS, MINISTRY_GROUP_TITLE, groupEditPath, groupIdFromState, groupKindLabel, groupStatusLabel } from '../utils/ministryGroupUtils'
import { GroupActivitiesTab } from './partials/GroupActivitiesTab'
import { GroupMeetingsTab } from './partials/GroupMeetingsTab'
import { GroupMembersTab } from './partials/GroupMembersTab'

type TabKey = 'members' | 'activities' | 'meetings'

const TABS = [
  { key: 'members' as const, id: 'tabGroupMembers', label: 'Members', icon: <Icon as={Users} /> },
  { key: 'activities' as const, id: 'tabGroupActivities', label: 'Activities', icon: <Icon as={CalendarClock} /> },
  { key: 'meetings' as const, id: 'tabGroupMeetings', label: 'Minutes Of Meeting', icon: <Icon as={NotebookPen} /> },
]

/** The details of one group (legacy `View-Ministries-Group-Details`): its facts, and the Members, Activities and Minutes Of Meeting tabs. A leader of an active body can open it for editing. */
function MinistryGroupDetail({ id }: { id: number }) {
  //#region Hooks
  const navigate = useNavigate()
  const group = useMinistryGroup(id)
  //#endregion

  //#region States
  const [tab, setTab] = useState<TabKey>('members')
  //#endregion

  //#region Render
  if (group.isLoading) return <PageSpinner />
  if (group.error || !group.data) return <Alert tone="danger" title={MINISTRY_GROUP_TITLE}>{errorMessage(group.error)}</Alert>
  const data = group.data
  const editPath = groupEditPath(data.kind)

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={MINISTRY_GROUP_TITLE}
        actions={(
          <>
            <Button id="btnBackGroup" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(MINISTRY_GROUP_PATHS.list) }}>Back</Button>
            <Show when={data.canEdit && editPath}>
              <Button id="btnEditGroup" variant="primary" startIcon={<Icon as={Pencil} />} onClick={() => { if (editPath) void navigate(editPath, { state: { id: data.id } }) }}>Edit</Button>
            </Show>
          </>
        )}
      />
      <PagePanel>
        <SecondaryCard title={data.name} actions={<Badge tone={data.isActive ? 'success' : 'neutral'} dot>{groupStatusLabel(data.isActive)}</Badge>}>
          <Grid cols={2}>
            <Fact id="txtGroupKind" label="Type" value={groupKindLabel(data.kind)} />
            <Fact id="txtGroupEstablishedOn" label="Establishment Date" value={formatDate(data.establishedOn)} />
            <Fact id="txtGroupVision" label="Vision" value={data.vision} multiline />
            <Fact id="txtGroupMission" label="Mission" value={data.mission} multiline />
            <Fact id="txtGroupDescription" label="Description" value={data.description} multiline />
          </Grid>
        </SecondaryCard>
        <Stack gap={3}>
          <ButtonNavbar id="navGroup" ariaLabel="Choose Section" items={TABS} value={tab} onChange={setTab} />
          <Show when={tab === 'members'}>
            <GroupMembersTab ministryId={data.id} />
          </Show>
          <Show when={tab === 'activities'}>
            <GroupActivitiesTab ministryId={data.id} />
          </Show>
          <Show when={tab === 'meetings'}>
            <GroupMeetingsTab ministryId={data.id} />
          </Show>
        </Stack>
      </PagePanel>
    </Stack>
  )
  //#endregion
}

/** The details screen of a group (`/view-ministry-group`): the id comes in `location.state`; without it the screen returns to the list. */
export default function MinistryGroupDetailPage() {
  const id = groupIdFromState(useLocation().state)
  if (id === undefined) return <Navigate to={MINISTRY_GROUP_PATHS.list} replace />
  return <MinistryGroupDetail key={id} id={id} />
}
