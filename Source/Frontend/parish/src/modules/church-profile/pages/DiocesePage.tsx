import { Church, House, Map } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, PagePanel, Show, Stack, StatCard } from '@app/components/layout'
import { Alert, SecondaryCard, Icon, PageSpinner, RichTextView } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useDiocese } from '../hooks/useChurchProfile'
import { dioceseAddressLine } from '../utils/churchProfileUtils'

const PAGE_TITLE = 'Diocese'

/**
 * Diocese (legacy `diocese-details`, read only): the diocese the parish belongs to, with the bishop, the contact details, the history and the
 * counts of parishes, mission parishes and vicariates. The legacy member, council and group counters were wrong and come back with their phases.
 */
export default function DiocesePage() {
  //#region Hooks
  const diocese = useDiocese()
  //#endregion

  //#region Render
  if (diocese.isLoading) return <PageSpinner />
  if (diocese.error || !diocese.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(diocese.error)}</Alert>

  const data = diocese.data

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
        <Grid cols={3}>
          <StatCard label="Parishes" value={String(data.parishCount)} icon={<Icon as={Church} size="md" />} />
          <StatCard label="Mission Parishes" value={String(data.missionParishCount)} tone="info" icon={<Icon as={House} size="md" />} />
          <StatCard label="Vicariates" value={String(data.vicariateCount)} tone="warning" icon={<Icon as={Map} size="md" />} />
        </Grid>
        <SecondaryCard title="Diocese Information">
          <Grid cols={3}>
            <Fact id="txtDioceseName" label="Name" value={data.name} />
            <Fact id="txtDioceseCode" label="Id" value={data.code} />
            <Fact id="txtDioceseMotto" label="Motto" value={data.motto} />
            <Fact id="txtDioceseBishop" label="Bishop" value={data.bishopName} />
            <Fact id="txtDioceseBishopEmail" label="Bishop Email" value={data.bishopEmail} />
            <Fact id="txtDioceseStartDate" label="Start Date" value={formatDate(data.startedOn)} />
            <Fact id="txtDioceseEstablishmentDate" label="Establishment Date" value={formatDate(data.establishedOn)} />
          </Grid>
        </SecondaryCard>
        <SecondaryCard title="Contact Details">
          <Grid cols={3}>
            <Fact id="txtDioceseAddress" label="Address" value={dioceseAddressLine(data)} />
            <Fact id="txtDioceseEmail" label="Email" value={data.email} />
            <Fact id="txtDioceseMobile" label="Mobile Number" value={data.mobile} />
            <Fact id="txtDiocesePhone" label="Phone" value={data.phone} />
            <Fact id="txtDioceseFax" label="Fax" value={data.fax} />
            <Fact id="txtDioceseWebsite" label="Website" value={data.website} />
          </Grid>
        </SecondaryCard>
        <Show when={data.history}>
          <SecondaryCard title="History">
            <RichTextView id="txtDioceseHistory" value={data.history} />
          </SecondaryCard>
        </Show>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
