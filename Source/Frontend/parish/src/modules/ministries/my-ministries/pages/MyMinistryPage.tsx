import { ArrowLeft, Pencil } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, PagePanel, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, SecondaryCard, Icon, PageSpinner } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useMyMinistry } from '../hooks/useMyMinistries'
import { editTarget, myMinistryKind, myMinistryStateFrom } from '../utils/myMinistryUtils'
import { MyMinistryActivitiesTable, MyMinistryMeetingsTable, MyMinistryMembersTable } from './partials/MyMinistryTables'

/** The read-only detail of one of the user's ministries (`/ministry-group`, the ministry in `location.state`; legacy `View-Ministries-Group-Details`). */
export default function MyMinistryPage() {
  const { state } = useLocation()
  const route = myMinistryStateFrom(state)
  if (!route) return <Navigate to="/ministry-groups" replace />
  return <MyMinistryDetail key={route.ministryId} ministryId={route.ministryId} />
}

/**
 * The ministry (kind, establishment date, status, vision, mission, description), its members, its activities and its minutes of meeting, read only. A ministry
 * the user is not an active member of answers "No Record Found." from the API.
 */
function MyMinistryDetail({ ministryId }: { ministryId: number }) {
  //#region Hooks
  const navigate = useNavigate()
  const ministry = useMyMinistry(ministryId)
  //#endregion

  //#region Render
  const pageTitle = ministry.data?.name ?? 'Ministry Details'
  if (ministry.isLoading) return <PageSpinner />
  if (ministry.error || !ministry.data) return <Alert tone="danger" title={pageTitle}>{errorMessage(ministry.error)}</Alert>

  const data = ministry.data
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={pageTitle}
        actions={
          <Row gap={2}>
            <Button id="btnBackToGroups" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/ministry-groups') }}>Back</Button>
            <Show when={data.canEdit && data.isActive}>
              <Button id="btnEditGroup" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(editTarget(data, false).path, { state: editTarget(data, false).state }) }}>Edit</Button>
            </Show>
          </Row>
        }
      />
      <PagePanel>
        <SecondaryCard title="About" actions={<Badge tone={data.isActive ? 'success' : 'danger'} dot>{data.isActive ? 'Active' : 'Inactive'}</Badge>}>
          <Grid cols={3}>
            <Fact id="txtGroupKind" label="Kind" value={myMinistryKind(data.kind).label} />
            <Fact id="txtGroupEstablishedOn" label="Date Established" value={formatDate(data.establishedOn)} />
            <Fact id="txtGroupVision" label="Vision" value={data.vision} />
            <Fact id="txtGroupMission" label="Mission" value={data.mission} />
            <Fact id="txtGroupDescription" label="Description" value={data.description} />
          </Grid>
        </SecondaryCard>
        <SecondaryCard title="Ministry Members">
          <MyMinistryMembersTable members={data.members} />
        </SecondaryCard>
        <SecondaryCard title="Ministry Activities">
          <MyMinistryActivitiesTable ministryId={ministryId} pageTitle={pageTitle} />
        </SecondaryCard>
        <SecondaryCard title="Minutes Of Meeting">
          <MyMinistryMeetingsTable ministryId={ministryId} pageTitle={pageTitle} />
        </SecondaryCard>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
