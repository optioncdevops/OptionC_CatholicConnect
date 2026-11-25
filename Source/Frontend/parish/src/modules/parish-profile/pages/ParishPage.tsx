import { House, Pencil } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, Badge, Button, SecondaryCard, Icon, PageSpinner, RichTextView } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { formatDate } from '@app/utilities/dateFormat'
import { useParishLogo, useParishProfile } from '../hooks/useParishProfile'
import { clergyRoleTone, parishAddressLine } from '../utils/parishProfileUtils'

const PAGE_TITLE = 'Parish'

/**
 * Parish (legacy `parish-details` and `parish-profile`, one page): the parish of the signed-in user with its logo, the names of the diocese, vicariate and
 * pastor, the contact details, the pastor and clergy, the mission parishes and the history. A Read/Write role gets the Edit button (`/edit-parish`).
 */
export default function ParishPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/parish')
  const missionAccess = useFeatureAccess('/mission-parishes')
  const detail = useParishProfile()
  const logo = useParishLogo(detail.data?.parish.hasLogo)
  const logoUrl = useObjectUrl(logo.data)
  //#endregion

  //#region Handlers
  const openEdit = () => { void navigate('/edit-parish') }
  const openMissionParishes = () => { void navigate('/mission-parishes') }
  //#endregion

  //#region Render
  if (detail.isLoading) return <PageSpinner />
  if (detail.error || !detail.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(detail.error)}</Alert>

  const { parish, clergy, missionParishes } = detail.data

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnEditParish" startIcon={<Icon as={Pencil} />} onClick={openEdit}>Edit Parish</Button>
          </Show>
        }
      />
      <PagePanel>
        <SecondaryCard title="Parish Information">
          <Stack gap={5}>
            <Row gap={4} wrap>
              <Avatar name={parish.name} src={logoUrl} size="lg" />
              <Stack gap={1}>
                <Text id="txtParishName" size="md" weight="semibold">{parish.name}</Text>
                <Text id="txtParishCode" tone="muted">{`Id: ${parish.code}`}</Text>
              </Stack>
            </Row>
            <Grid cols={3}>
              <Fact id="txtParishPatron" label="Patron" value={parish.patron} />
              <Fact id="txtParishDiocese" label="Diocese" value={parish.dioceseName} />
              <Fact id="txtParishVicariate" label="Vicariate" value={parish.vicariateName} />
              <Fact id="txtParishPastor" label="Pastor" value={parish.pastorName} />
              <Fact id="txtParishStartDate" label="Start Date" value={formatDate(parish.startedOn)} />
              <Fact id="txtParishEstablishmentDate" label="Establishment Date" value={formatDate(parish.establishedOn)} />
            </Grid>
          </Stack>
        </SecondaryCard>
        <SecondaryCard title="Contact Details">
          <Grid cols={3}>
            <Fact id="txtParishAddress" label="Address" value={parishAddressLine(parish)} />
            <Fact id="txtParishLandmark" label="Landmark" value={parish.landmark} />
            <Fact id="txtParishMobile" label="Mobile Number" value={parish.mobile} />
            <Fact id="txtParishLandline" label="Phone (Landline)" value={parish.landline} />
            <Fact id="txtParishEmail" label="Email" value={parish.email} />
            <Fact id="txtParishWebsite" label="Website" value={parish.website} />
          </Grid>
        </SecondaryCard>
        <Grid cols={2}>
          <SecondaryCard title="Pastor And Clergy">
            <Show when={clergy.length === 0}>
              <Text id="txtNoClergy" tone="muted">No Pastor Or Clergy Assigned.</Text>
            </Show>
            <Stack gap={3}>
              {clergy.map((member) => (
                <Row key={member.userId} gap={3} wrap>
                  <Badge tone={clergyRoleTone(member.roleId)}>{member.roleName}</Badge>
                  <Text id={`txtClergy${String(member.userId)}`} weight="medium">{member.name}</Text>
                  <Text tone="muted">{member.email}</Text>
                </Row>
              ))}
            </Stack>
          </SecondaryCard>
          <SecondaryCard
            title="Mission Parishes"
            description={`${String(parish.missionParishCount)} mission ${parish.missionParishCount === 1 ? 'parish' : 'parishes'}`}
            actions={
              <Show when={missionAccess.canRead}>
                <Button id="btnMissionParishes" variant="outline" size="sm" startIcon={<Icon as={House} />} onClick={openMissionParishes}>View Mission Parishes</Button>
              </Show>
            }
          >
            <Show when={missionParishes.length === 0}>
              <Text id="txtNoMissionParishes" tone="muted">No Mission Parishes Yet.</Text>
            </Show>
            <Stack gap={3}>
              {missionParishes.map((mission) => (
                <Row key={mission.id} gap={3} wrap>
                  <Text id={`txtMissionParish${String(mission.id)}`} weight="medium">{mission.name}</Text>
                  <Text tone="muted">{`${mission.code} - ${mission.patron} - ${mission.city}`}</Text>
                </Row>
              ))}
            </Stack>
          </SecondaryCard>
        </Grid>
        <Show when={parish.history || parish.notes}>
          <Grid cols={2}>
            <SecondaryCard title="History">
              <RichTextView id="txtParishHistory" value={parish.history} />
            </SecondaryCard>
            <SecondaryCard title="Notes">
              <Text id="txtParishNotes">{parish.notes ?? '-'}</Text>
            </SecondaryCard>
          </Grid>
        </Show>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
