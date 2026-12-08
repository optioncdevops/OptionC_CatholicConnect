import { Church, House, Map, MapPin, NotebookPen } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, EmptyState, Icon, PageSpinner, TertiaryCard } from '@app/components/ui'
import { KpiCard, Section, SectionPanel } from '@app/components/workspace'
import { formatDate } from '@app/utilities/dateFormat'
import { useVicariate } from '../hooks/useChurchProfile'
import { isNotFound } from '../utils/churchProfileUtils'

const PAGE_TITLE = 'Vicariate'

/**
 * Vicariate (legacy `vicariate-details`, read only): the vicariate the parish belongs to, with the vicar, the contact details and the counts of
 * parishes and mission parishes. A parish without a vicariate sees the API's message as an empty state (the legacy page threw).
 * Laid out like the Parish 360 View: one `SectionPanel` of hairline `Section`s, the two counts as dashboard `KpiCard`s (soft tone, the line under the bottom hairline).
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
        <SectionPanel>
          <Section id="secVicariateNone" title="Vicariate Information" description="The vicariate this parish belongs to" icon={<Icon as={Map} size="lg" />}>
            <EmptyState icon={<Icon as={Map} size="lg" />} title={errorMessage(vicariate.error)} />
          </Section>
        </SectionPanel>
      </Stack>
    )
  }
  if (vicariate.error || !vicariate.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(vicariate.error)}</Alert>

  const data = vicariate.data

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <SectionPanel>
        <Section id="secVicariateGlance" title="Vicariate At A Glance" description="The parishes grouped in this vicariate" icon={<Icon as={Map} size="lg" />}>
          <Grid cols={2}>
            <KpiCard label="Parishes" value={String(data.parishCount)} zero={data.parishCount === 0} tone="primary" icon={<Icon as={Church} size="lg" />} actions={<Text tone="muted" size="sm">Parishes in the vicariate</Text>} />
            <KpiCard label="Mission Parishes" value={String(data.missionParishCount)} zero={data.missionParishCount === 0} tone="info" icon={<Icon as={House} size="lg" />} actions={<Text tone="muted" size="sm">Missions served by parishes</Text>} />
          </Grid>
        </Section>

        <Section id="secVicariateInformation" title="Vicariate Information" description="Name, vicar and key dates" icon={<Icon as={Map} size="lg" />}>
          <TertiaryCard>
            <Grid cols={3}>
              <Fact id="txtVicariateName" label="Name" value={data.name} />
              <Fact id="txtVicariateCode" label="Id" value={data.code} />
              <Fact id="txtVicariateDiocese" label="Diocese" value={data.dioceseName} />
              <Fact id="txtVicariateVicar" label="Vicar" value={data.vicarName} />
              <Fact id="txtVicariateVicarEmail" label="Vicar Email" value={data.vicarEmail} />
              <Fact id="txtVicariateStartDate" label="Start Date" value={formatDate(data.startedOn)} />
              <Fact id="txtVicariateEstablishmentDate" label="Establishment Date" value={formatDate(data.establishedOn)} />
            </Grid>
          </TertiaryCard>
        </Section>

        <Section id="secVicariateContact" title="Contact Details" description="How to reach the vicariate" icon={<Icon as={MapPin} size="lg" />}>
          <TertiaryCard>
            <Grid cols={3}>
              <Fact id="txtVicariateMobile" label="Mobile Number" value={data.mobile} />
              <Fact id="txtVicariateLandline" label="Phone (Landline)" value={data.landline} />
              <Fact id="txtVicariateEmail" label="Email" value={data.email} />
            </Grid>
          </TertiaryCard>
        </Section>

        <Show when={data.notes}>
          <Section id="secVicariateNotes" title="Notes" description="Remarks kept with the record" icon={<Icon as={NotebookPen} size="lg" />}>
            <Text id="txtVicariateNotes">{data.notes}</Text>
          </Section>
        </Show>
      </SectionPanel>
    </Stack>
  )
  //#endregion
}
