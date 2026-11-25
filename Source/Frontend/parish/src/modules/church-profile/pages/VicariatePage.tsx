import { Church, House, Map } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, PagePanel, Show, Stack, StatCard, Text } from '@app/components/layout'
import { Alert, SecondaryCard, EmptyState, Icon, PageSpinner } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useVicariate } from '../hooks/useChurchProfile'
import { isNotFound } from '../utils/churchProfileUtils'

const PAGE_TITLE = 'Vicariate'

/**
 * Vicariate (legacy `vicariate-details`, read only): the vicariate the parish belongs to, with the vicar, the contact details and the counts of
 * parishes and mission parishes. A parish without a vicariate sees the API's message as an empty state (the legacy page threw).
 */
export default function VicariatePage() {
  //#region Hooks
  const vicariate = useVicariate()
  //#endregion

  //#region Render
  if (vicariate.isLoading) return <PageSpinner />
  if (vicariate.error && isNotFound(vicariate.error)) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
        <SecondaryCard>
          <EmptyState icon={<Icon as={Map} size="lg" />} title={errorMessage(vicariate.error)} />
        </SecondaryCard>
      </Stack>
    )
  }
  if (vicariate.error || !vicariate.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(vicariate.error)}</Alert>

  const data = vicariate.data

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
        <Grid cols={2}>
          <StatCard label="Parishes" value={String(data.parishCount)} icon={<Icon as={Church} size="md" />} />
          <StatCard label="Mission Parishes" value={String(data.missionParishCount)} tone="info" icon={<Icon as={House} size="md" />} />
        </Grid>
        <SecondaryCard title="Vicariate Information">
          <Grid cols={3}>
            <Fact id="txtVicariateName" label="Name" value={data.name} />
            <Fact id="txtVicariateCode" label="Id" value={data.code} />
            <Fact id="txtVicariateDiocese" label="Diocese" value={data.dioceseName} />
            <Fact id="txtVicariateVicar" label="Vicar" value={data.vicarName} />
            <Fact id="txtVicariateVicarEmail" label="Vicar Email" value={data.vicarEmail} />
            <Fact id="txtVicariateStartDate" label="Start Date" value={formatDate(data.startedOn)} />
            <Fact id="txtVicariateEstablishmentDate" label="Establishment Date" value={formatDate(data.establishedOn)} />
          </Grid>
        </SecondaryCard>
        <SecondaryCard title="Contact Details">
          <Grid cols={3}>
            <Fact id="txtVicariateMobile" label="Mobile Number" value={data.mobile} />
            <Fact id="txtVicariateLandline" label="Phone (Landline)" value={data.landline} />
            <Fact id="txtVicariateEmail" label="Email" value={data.email} />
          </Grid>
        </SecondaryCard>
        <Show when={data.notes}>
          <SecondaryCard title="Notes">
            <Text id="txtVicariateNotes">{data.notes}</Text>
          </SecondaryCard>
        </Show>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
