import { CalendarClock, Church, History, House, MapPin, NotebookPen, Pencil, UserRound } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, Badge, Button, EmptyState, Icon, PageSpinner, RichTextView, TertiaryCard } from '@app/components/ui'
import { CardLink, RowList, Section, SectionPanel, SectionRow } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { formatDate } from '@app/utilities/dateFormat'
import { useParishLogo, useParishProfile } from '../hooks/useParishProfile'
import { clergyRoleTone, parishAddressLine } from '../utils/parishProfileUtils'
import { PastorHistoryTable } from './partials/PastorHistoryTable'

const PAGE_TITLE = 'Parish'

/**
 * Parish (legacy `parish-details` and `parish-profile`, one page): the parish of the signed-in user with its logo, the names of the diocese, vicariate and
 * parish priest, the contact details, the parish priest and clergy (pastors, associate and assistant pastors), the mission parishes, the history and, at the bottom, the Pastor History grid (`GetPastorHistory`). A Read/Write role gets the Edit button (`/edit-parish`).
 * Laid out like the Parish 360 View and the form pages: one `SectionPanel` (title band on top, light surface) of hairline `Section`s with a soft icon tile,
 * a bold title and one description line; the identity shows the Id and the diocese and vicariate as pills.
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
  //#endregion

  //#region Render
  if (detail.isLoading) return <PageSpinner />
  if (detail.error || !detail.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(detail.error)}</Alert>

  const { parish, clergy, missionParishes } = detail.data
  const pills = [parish.dioceseName, parish.vicariateName].filter((pill): pill is string => Boolean(pill))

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
      <SectionPanel>
        <Section id="secParishInformation" title="Parish Information" description="Identity, patron and key dates" icon={<Icon as={Church} size="lg" />}>
          <Stack gap={5}>
            <Row gap={4} wrap>
              <Avatar name={parish.name} src={logoUrl} size="lg" />
              <Stack gap={1}>
                <Text id="txtParishName" size="lg" weight="semibold">{parish.name}</Text>
                <Row gap={2} wrap>
                  <Badge tone="neutral">{`Id: ${parish.code}`}</Badge>
                  {pills.map((pill) => <Badge key={pill} tone="primary">{pill}</Badge>)}
                </Row>
              </Stack>
            </Row>
            <TertiaryCard>
              <Grid cols={3}>
                <Fact id="txtParishPatron" label="Patron" value={parish.patron} />
                <Fact id="txtParishDiocese" label="Diocese" value={parish.dioceseName} />
                <Fact id="txtParishVicariate" label="Deanery" value={parish.vicariateName} />
                <Fact id="txtParishPastor" label="Parish Priest" value={parish.pastorName} />
                <Fact id="txtParishStartDate" label="Start Date" value={formatDate(parish.startedOn)} />
                <Fact id="txtParishEstablishmentDate" label="Establishment Date" value={formatDate(parish.establishedOn)} />
              </Grid>
            </TertiaryCard>
          </Stack>
        </Section>

        <Section id="secParishContact" title="Contact Details" description="Where to find and how to reach the parish" icon={<Icon as={MapPin} size="lg" />}>
          <TertiaryCard>
            <Grid cols={3}>
              <Fact id="txtParishAddress" label="Address" value={parishAddressLine(parish)} />
              <Fact id="txtParishLandmark" label="Landmark" value={parish.landmark} />
              <Fact id="txtParishMobile" label="Mobile Number" value={parish.mobile} />
              <Fact id="txtParishLandline" label="Phone (Landline)" value={parish.landline} />
              <Fact id="txtParishEmail" label="Email" value={parish.email} />
              <Fact id="txtParishWebsite" label="Website" value={parish.website} />
            </Grid>
          </TertiaryCard>
        </Section>

        <SectionRow>
          <Section id="secParishClergy" title="Parish Priest And Clergy" description="The parish priest and the pastors serving the parish" icon={<Icon as={UserRound} size="lg" />}>
            {clergy.length === 0 ? (
              <EmptyState compact title="No Parish Priest Or Clergy Assigned." icon={<Icon as={UserRound} size="md" />} />
            ) : (
              <RowList
                id="ParishClergy"
                items={clergy.map((member) => ({
                  id: String(member.userId),
                  leading: <Avatar name={member.name} size="md" />,
                  primary: member.name,
                  secondary: member.email,
                  action: <Badge tone={clergyRoleTone(member)}>{member.roleName}</Badge>,
                }))}
              />
            )}
          </Section>
          <Section
            id="secParishMissionParishes"
            title="Mission Parishes"
            description={`${String(parish.missionParishCount)} mission ${parish.missionParishCount === 1 ? 'parish' : 'parishes'}`}
            icon={<Icon as={House} size="lg" />}
            actions={missionAccess.canRead ? <CardLink id="lnkMissionParishes" to="/mission-parishes" arrow description="View mission parishes">View All</CardLink> : undefined}
          >
            {missionParishes.length === 0 ? (
              <EmptyState compact title="No Mission Parishes Yet." icon={<Icon as={House} size="md" />} />
            ) : (
              <RowList
                id="ParishMission"
                items={missionParishes.map((mission) => ({
                  id: String(mission.id),
                  primary: mission.name,
                  secondary: `${mission.code} - ${mission.patron} - ${mission.city}`,
                }))}
              />
            )}
          </Section>
        </SectionRow>

        <Show when={parish.history || parish.notes}>
          <SectionRow>
            <Section id="secParishHistory" title="History" description="The story of the parish" icon={<Icon as={History} size="lg" />}>
              <RichTextView id="txtParishHistory" value={parish.history} />
            </Section>
            <Section id="secParishNotes" title="Notes" description="Remarks kept with the record" icon={<Icon as={NotebookPen} size="lg" />}>
              <Text id="txtParishNotes">{parish.notes ?? '-'}</Text>
            </Section>
          </SectionRow>
        </Show>

        <Section id="secParishPastorHistory" title="Pastor History" description="The priests who have served the parish, newest first" icon={<Icon as={CalendarClock} size="lg" />}>
          <PastorHistoryTable />
        </Section>
      </SectionPanel>
    </Stack>
  )
  //#endregion
}
