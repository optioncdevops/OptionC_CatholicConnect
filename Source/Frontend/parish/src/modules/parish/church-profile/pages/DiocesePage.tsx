import { Church, History, House, Landmark, Map, MapPin } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Icon, PageSpinner, RichTextView, TertiaryCard } from '@app/components/ui'
import { KpiCard, Section, SectionPanel } from '@app/components/workspace'
import { formatDate } from '@app/utilities/dateFormat'
import { useDiocese } from '../hooks/useChurchProfile'
import { dioceseAddressLine } from '../utils/churchProfileUtils'

const PAGE_TITLE = 'Diocese'

/**
 * Diocese (legacy `diocese-details`, read only): the diocese the parish belongs to, with the bishop, the contact details, the history and the
 * counts of parishes, mission parishes and vicariates. The legacy member, council and group counters were wrong and come back with their phases.
 * Laid out like the Parish 360 View: one `SectionPanel` of hairline `Section`s (soft icon tile, bold title, description line), the three counts as dashboard `KpiCard`s (soft tone, the line under the bottom hairline).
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
      <SectionPanel>
        <Section id="secDioceseGlance" title="Diocese At A Glance" description="The parishes and deaneries of the diocese" icon={<Icon as={Landmark} size="lg" />}>
          <Grid cols={3}>
            <FigureTile label="Parishes" value={String(data.parishCount)} zero={data.parishCount === 0} hint="Parishes in the diocese" icon={<Icon as={Church} size="md" />} />
            <FigureTile label="Mission Parishes" value={String(data.missionParishCount)} zero={data.missionParishCount === 0} tone="info" hint="Missions served by parishes" icon={<Icon as={House} size="md" />} />
            <FigureTile label="Deaneries" value={String(data.vicariateCount)} zero={data.vicariateCount === 0} tone="gold" hint="Groups of neighbouring parishes" icon={<Icon as={Map} size="md" />} />
          </Grid>
        </Section>

        <Section id="secDioceseInformation" title="Diocese Information" description="Name, bishop and key dates" icon={<Icon as={Landmark} size="lg" />}>
          <TertiaryCard>
            <Grid cols={3}>
              <Fact id="txtDioceseName" label="Name" value={data.name} />
              <Fact id="txtDioceseCode" label="Id" value={data.code} />
              <Fact id="txtDioceseMotto" label="Motto" value={data.motto} />
              <Fact id="txtDioceseBishop" label="Bishop" value={data.bishopName} />
              <Fact id="txtDioceseBishopEmail" label="Bishop Email" value={data.bishopEmail} />
              <Fact id="txtDioceseStartDate" label="Start Date" value={formatDate(data.startedOn)} />
              <Fact id="txtDioceseEstablishmentDate" label="Establishment Date" value={formatDate(data.establishedOn)} />
            </Grid>
          </TertiaryCard>
        </Section>

        <Section id="secDioceseContact" title="Contact Details" description="Where to find and how to reach the diocese" icon={<Icon as={MapPin} size="lg" />}>
          <TertiaryCard>
            <Grid cols={3}>
              <Fact id="txtDioceseAddress" label="Address" value={dioceseAddressLine(data)} />
              <Fact id="txtDioceseEmail" label="Email" value={data.email} />
              <Fact id="txtDioceseMobile" label="Mobile Number" value={data.mobile} />
              <Fact id="txtDiocesePhone" label="Phone" value={data.phone} />
              <Fact id="txtDioceseFax" label="Fax" value={data.fax} />
              <Fact id="txtDioceseWebsite" label="Website" value={data.website} />
            </Grid>
          </TertiaryCard>
        </Section>

        <Show when={data.history}>
          <Section id="secDioceseHistory" title="History" description="The story of the diocese" icon={<Icon as={History} size="lg" />}>
            <RichTextView id="txtDioceseHistory" value={data.history} />
          </Section>
        </Show>
      </SectionPanel>
    </Stack>
  )
  //#endregion
}
