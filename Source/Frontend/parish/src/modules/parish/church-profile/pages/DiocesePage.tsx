import { Church, History, Landmark, Map, MapPin, UserRound } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, PageHeader, Row, Show, Stack } from '@app/components/layout'
import { BentoCell, BentoGrid, DefinitionGrid, IdentityHero, MetricCard, PanelBody, PortalCard } from '@app/components/portal'
import { SectionPanel } from '@app/components/workspace'
import { Alert, Avatar, Icon, PageSpinner, RichTextView } from '@app/components/ui'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { intToText } from '@app/utilities/valueConvert'
import { formatDate } from '@app/utilities/dateFormat'
import { useDiocese } from '../hooks/useChurchProfile'
import { dioceseAddressLine } from '../utils/churchProfileUtils'

const PAGE_TITLE = 'Diocese'

/**
 * Diocese (legacy `diocese-details`, read only): the diocese the parish belongs to, with the bishop, the contact details, the history and the counts of parishes and deaneries. The legacy member, council and group counters were wrong
 * and come back with their phases. Drawn as the dashboards are: the portal greeting (the diocese's own name and motto), then a bento of `PortalCard`s: the two counts, the diocese information, the bishop beside the contact details,
 * and the history across the page.
 */
export default function DiocesePage() {
  //#region Hooks
  usePageTitle(PAGE_TITLE)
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
        <PanelBody>
      <BentoGrid>
        <BentoCell span={7}>
          <IdentityHero id="crdDioceseHero" name={data.name} eyebrow="Diocese" place={dioceseAddressLine(data)} />
        </BentoCell>
        <BentoCell span={5}>
          <PortalCard id="cardDioceseGlance" title="Diocese At A Glance" description="The parishes and deaneries of the diocese" icon={<Icon as={Landmark} size="md" />}>
            <Grid cols={2}>
              <MetricCard id="crdDioceseParishes" label="Parishes" value={intToText(data.parishCount)} zero={data.parishCount === 0} hint="In the diocese" icon={<Icon as={Church} size="md" />} />
              <MetricCard id="crdDioceseDeaneries" label="Deaneries" value={intToText(data.vicariateCount)} zero={data.vicariateCount === 0} hint="Neighboring parishes" icon={<Icon as={Map} size="md" />} />
            </Grid>
          </PortalCard>
        </BentoCell>
        <BentoCell span={7}>
          <PortalCard id="cardDioceseInformation" title="Diocese Information" description="Name, identity and key dates" icon={<Icon as={Landmark} size="md" />}>
            <DefinitionGrid
              columns={3}
              items={[
                { id: 'txtDioceseName', label: 'Name', value: data.name },
                { id: 'txtDioceseCode', label: 'Id', value: data.code },
                { id: 'txtDioceseMotto', label: 'Motto', value: data.motto },
                { id: 'txtDioceseStartDate', label: 'Start Date', value: formatDate(data.startedOn) },
                { id: 'txtDioceseEstablishmentDate', label: 'Establishment Date', value: formatDate(data.establishedOn) },
              ]}
            />
          </PortalCard>
        </BentoCell>

        <BentoCell span={5}>
          <PortalCard id="cardDioceseBishop" title="Bishop" description="The shepherd of the diocese" icon={<Icon as={UserRound} size="md" />}>
            <Row gap={4}>
              <Avatar name={data.bishopName ?? data.name} size="lg" />
              <DefinitionGrid
                columns={2}
                items={[
                  { id: 'txtDioceseBishop', label: 'Bishop', value: data.bishopName },
                  { id: 'txtDioceseBishopEmail', label: 'Bishop Email', value: data.bishopEmail },
                ]}
              />
            </Row>
          </PortalCard>
        </BentoCell>
        <BentoCell span={12}>
          <PortalCard id="cardDioceseContact" title="Contact Details" description="Where to find and how to reach the diocese" icon={<Icon as={MapPin} size="md" />}>
            <DefinitionGrid
              columns={3}
              items={[
                { id: 'txtDioceseAddress', label: 'Address', value: dioceseAddressLine(data) },
                { id: 'txtDioceseEmail', label: 'Email', value: data.email },
                { id: 'txtDioceseMobile', label: 'Mobile Number', value: data.mobile },
                { id: 'txtDiocesePhone', label: 'Phone', value: data.phone },
                { id: 'txtDioceseFax', label: 'Fax', value: data.fax },
                { id: 'txtDioceseWebsite', label: 'Website', value: data.website },
              ]}
            />
          </PortalCard>
        </BentoCell>

        <Show when={data.history}>
          <BentoCell span={12}>
            <PortalCard id="cardDioceseHistory" title="History" description="The story of the diocese" icon={<Icon as={History} size="md" />}>
              <RichTextView id="txtDioceseHistory" value={data.history} />
            </PortalCard>
          </BentoCell>
        </Show>
      </BentoGrid>
        </PanelBody>
      </SectionPanel>
    </Stack>
  )
  //#endregion
}
