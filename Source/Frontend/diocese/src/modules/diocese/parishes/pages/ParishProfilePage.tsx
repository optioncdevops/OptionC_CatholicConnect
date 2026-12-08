import { ArrowLeft, Pencil } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, PagePanel, Row, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner, RichTextView, SecondaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useParish } from '../hooks/useParishes'
import { CLERGY_ROLE, PARISH_MISSION_PATHS, PARISH_PATHS, clergyNames, parishAddress, parishIdFromState } from '../utils/parishUtils'
import { MissionParishGrid } from './partials/MissionParishGrid'

const PAGE_TITLE = 'Parish Profile'

/**
 * The profile of one parish (legacy `/parish-profile/:id`, read only; here `/parish-profile` with the id in `location.state`): its details,
 * administrator login, pastor and clergy, history and mission parishes, from one call. The legacy count tiles and the pastor history come
 * with the modules that own that data.
 */
export default function ParishProfilePage() {
  //#region Hooks
  const navigate = useNavigate()
  const id = parishIdFromState(useLocation().state)
  const access = useFeatureAccess(PARISH_PATHS.list)
  const missionAccess = useFeatureAccess(PARISH_MISSION_PATHS.list)
  const { data, isLoading, error } = useParish(id)
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={PARISH_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  if (error || !data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
  const { parish, administrator, clergy, missionParishes } = data

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2}>
            <Button id="btnBackToParishes" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(PARISH_PATHS.list) }}>Back</Button>
            {access.canWrite ? <Button id="btnEditParish" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(PARISH_PATHS.edit, { state: { id: parish.id } }) }}>Edit</Button> : null}
          </Row>
        }
      />
      <PagePanel>
        <Grid cols="2-1">
          <SecondaryCard title={parish.name} actions={<Badge tone="primary">{parish.code}</Badge>}>
            <Grid cols={3}>
              <Fact id="factPatron" label="Patron" value={parish.patron} />
              <Fact id="factVicariateName" label="Vicariate Name" value={parish.vicariateName} />
              <Fact id="factPastor" label="Parish Priest" value={parish.pastorName} />
              <Fact id="factStartDate" label="Start Date" value={formatDate(parish.startedOn)} />
              <Fact id="factEstablishmentDate" label="Establishment Date" value={formatDate(parish.establishedOn)} />
              <Fact id="factMobileNumber" label="Mobile Number" value={parish.mobile} />
              <Fact id="factPhone" label="Phone (Landline)" value={parish.landline} />
              <Fact id="factEmail" label="Email" value={parish.email} />
              <Fact id="factWebsite" label="Website" value={parish.website} />
            </Grid>
          </SecondaryCard>
          <Stack gap={6}>
            <SecondaryCard title="Clergy">
              <Stack gap={4}>
                <Fact id="factClergyPastor" label="Parish Priest" value={parish.pastorName} />
                <Fact id="factPastors" label="Pastors" value={clergyNames(clergy, CLERGY_ROLE.pastor)} />
                <Fact id="factAssociatePastors" label="Associate Pastors" value={clergyNames(clergy, CLERGY_ROLE.associatePastor)} />
                <Fact id="factAssistantPastors" label="Assistant Pastors" value={clergyNames(clergy, CLERGY_ROLE.assistantPastor)} />
              </Stack>
            </SecondaryCard>
            <SecondaryCard title="User Account">
              <Stack gap={4}>
                <Fact id="factAdminName" label="Name" value={administrator ? joinFilled([administrator.firstName, administrator.lastName], ' ') : null} />
                <Fact id="factAdminEmail" label="Email" value={administrator?.email} />
              </Stack>
            </SecondaryCard>
          </Stack>
        </Grid>
        <SecondaryCard title="Address">
          <Grid cols={2}>
            <Fact id="factAddress" label="Address" value={parishAddress(data)} />
            <Fact id="factLandmark" label="Landmark" value={parish.landmark} />
          </Grid>
        </SecondaryCard>
        <SecondaryCard title="History">
          <RichTextView id="txtParishHistory" value={parish.history} emptyText="No history recorded." />
        </SecondaryCard>
        <SecondaryCard title="Cluster Details" flush>
          <MissionParishGrid rows={missionParishes} canOpen={missionAccess.canRead} />
        </SecondaryCard>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
