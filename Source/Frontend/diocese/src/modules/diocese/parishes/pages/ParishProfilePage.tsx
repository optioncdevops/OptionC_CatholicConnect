import { ArrowLeft, Pencil } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, PagePanel, Row, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, RichTextView, SecondaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { formatPhoneDisplay } from '@app/utilities/inputFormat'
import { useParish } from '../hooks/useParishes'
import { landlineView } from '../../diocese/utils/landlineStorage'
import { CLERGY_ROLE, PARISH_PATHS, clergyNames, parishAddress, parishIdFromState } from '../utils/parishUtils'

const PAGE_TITLE = 'Parish Profile'

/**
 * The profile of one parish (legacy `/parish-profile/:id`, read only; here `/parish-profile` with the id in `location.state`): its details,
 * administrator login, pastor and clergy, history, from one call. The legacy count tiles and the pastor history come
 * with the modules that own that data.
 */
export default function ParishProfilePage() {
  //#region Hooks
  const navigate = useNavigate()
  const id = parishIdFromState(useLocation().state)
  const access = useFeatureAccess(PARISH_PATHS.list)
  const { data, isLoading, error } = useParish(id)
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={PARISH_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  if (error || !data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
  const { parish, administrator, clergy } = data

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
        <SecondaryCard id="cardParishBasicInformation" title="Basic Information">
          <Grid cols={4}>
            <Fact id="factParishId" label="Parish Id" value={parish.code} />
            <Fact id="factParishName" label="Parish Name" value={parish.name} />
            <Fact id="factPatron" label="Patron" value={parish.patron} />
            <Fact id="factVicariateName" label="Deanery" value={parish.vicariateName} />
            <Fact id="factStartDate" label="Start Date" value={formatDate(parish.startedOn)} />
            <Fact id="factEstablishmentDate" label="Establishment Date" value={formatDate(parish.establishedOn)} />
          </Grid>
        </SecondaryCard>
        <SecondaryCard id="cardParishClergy" title="Clergy">
          <Grid cols={4}>
            <Fact id="factClergyPastor" label="Parish Priest" value={parish.pastorName} />
            <Fact id="factPastors" label="Pastors" value={clergyNames(clergy, CLERGY_ROLE.pastor)} />
            <Fact id="factAssociatePastors" label="Associate Pastors" value={clergyNames(clergy, CLERGY_ROLE.associatePastor)} />
            <Fact id="factAssistantPastors" label="Assistant Pastors" value={clergyNames(clergy, CLERGY_ROLE.assistantPastor)} />
          </Grid>
        </SecondaryCard>
        <SecondaryCard id="cardParishContact" title="Contact">
          <Grid cols={4}>
            <Fact id="factMobileNumber" label="Mobile Number" value={formatPhoneDisplay(parish.mobile)} />
            <Fact id="factPhone" label="Phone (Landline)" value={landlineView(parish.landline)} />
            <Fact id="factEmail" label="Email" value={parish.email} />
            <Fact id="factWebsite" label="Website" value={parish.website} />
          </Grid>
        </SecondaryCard>
        <SecondaryCard id="cardParishAddress" title="Address">
          <Grid cols={4}>
            <Fact id="factAddress" label="Address" value={parishAddress(data)} />
            <Fact id="factLandmark" label="Landmark" value={parish.landmark} />
          </Grid>
        </SecondaryCard>
        <SecondaryCard id="cardParishUserAccount" title="User Account">
          <Grid cols={4}>
            <Fact id="factAdminName" label="Name" value={administrator ? joinFilled([administrator.firstName, administrator.lastName], ' ') : null} />
            <Fact id="factAdminEmail" label="Email" value={administrator?.email} />
          </Grid>
        </SecondaryCard>
        <SecondaryCard id="cardParishHistory" title="History">
          <RichTextView id="txtParishHistory" value={parish.history} emptyText="No history recorded." />
        </SecondaryCard>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
