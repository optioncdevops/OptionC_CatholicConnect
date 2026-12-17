import { Church, Map, MapPin, NotebookPen, UserRound } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { BentoCell, BentoGrid, DefinitionGrid, IdentityHero, MetricCard, PanelBody, PortalCard } from '@app/components/portal'
import { SectionPanel } from '@app/components/workspace'
import { Alert, Avatar, EmptyState, Icon, PageSpinner } from '@app/components/ui'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useVicariate } from '../hooks/useChurchProfile'
import { isNotFound } from '../utils/churchProfileUtils'

const PAGE_TITLE = 'Deanery'

/**
 * Vicariate (legacy `vicariate-details`, read only): the vicariate the parish belongs to, with the vicar, the contact details and the count of parishes. A parish without a deanery sees the API's message as an empty state (the legacy page threw).
 * Drawn like the Diocese page and the dashboards: the portal greeting (the deanery name and its diocese), then a bento of `PortalCard`s: the parish count beside the information, the vicar beside the contact details, and the notes.
 */
export default function VicariatePage() {
  //#region Hooks
  usePageTitle(PAGE_TITLE)
  const vicariate = useVicariate()
  //#endregion

  //#region Render
  if (vicariate.isLoading) return <PageSpinner />
  if (vicariate.error && isNotFound(vicariate.error)) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
        <SectionPanel>
          <PanelBody>
            <PortalCard id="cardVicariateNone" title="Deanery Information" description="The deanery this parish belongs to" icon={<Icon as={Map} size="md" />}>
          <EmptyState icon={<Icon as={Map} size="lg" />} title={errorMessage(vicariate.error)} />
        </PortalCard>
          </PanelBody>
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
        <PanelBody>
      <BentoGrid>
        <BentoCell span={7}>
          <IdentityHero id="crdVicariateHero" name={data.name} eyebrow={data.dioceseName} />
        </BentoCell>
        <BentoCell span={5}>
          <PortalCard id="cardVicariateGlance" title="Deanery At A Glance" description="The parishes grouped in this deanery" icon={<Icon as={Map} size="md" />}>
            <MetricCard id="crdVicariateParishes" label="Parishes" value={intToText(data.parishCount)} zero={data.parishCount === 0} hint="In the deanery" icon={<Icon as={Church} size="md" />} />
          </PortalCard>
        </BentoCell>
        <BentoCell span={7}>
          <PortalCard id="cardVicariateInformation" title="Deanery Information" description="Name, identity and key dates" icon={<Icon as={Map} size="md" />}>
            <DefinitionGrid
              columns={3}
              items={[
                { id: 'txtVicariateName', label: 'Name', value: data.name },
                { id: 'txtVicariateCode', label: 'Id', value: data.code },
                { id: 'txtVicariateDiocese', label: 'Diocese', value: data.dioceseName },
                { id: 'txtVicariateStartDate', label: 'Start Date', value: formatDate(data.startedOn) },
                { id: 'txtVicariateEstablishmentDate', label: 'Establishment Date', value: formatDate(data.establishedOn) },
              ]}
            />
          </PortalCard>
        </BentoCell>

        <BentoCell span={5}>
          <PortalCard id="cardVicariateVicar" title="Vicar" description="The head of the deanery" icon={<Icon as={UserRound} size="md" />}>
            <Row gap={4}>
              <Avatar name={data.vicarName === '' ? data.name : data.vicarName} size="lg" />
              <DefinitionGrid
                columns={2}
                items={[
                  { id: 'txtVicariateVicar', label: 'Vicar', value: data.vicarName },
                  { id: 'txtVicariateVicarEmail', label: 'Vicar Email', value: data.vicarEmail },
                ]}
              />
            </Row>
          </PortalCard>
        </BentoCell>
        <BentoCell span={12}>
          <PortalCard id="cardVicariateContact" title="Contact Details" description="How to reach the deanery" icon={<Icon as={MapPin} size="md" />}>
            <DefinitionGrid
              columns={3}
              items={[
                { id: 'txtVicariateMobile', label: 'Mobile Number', value: data.mobile },
                { id: 'txtVicariateLandline', label: 'Phone (Landline)', value: data.landline },
                { id: 'txtVicariateEmail', label: 'Email', value: data.email },
              ]}
            />
          </PortalCard>
        </BentoCell>

        <Show when={data.notes}>
          <BentoCell span={12}>
            <PortalCard id="cardVicariateNotes" title="Notes" description="Remarks kept with the record" icon={<Icon as={NotebookPen} size="md" />}>
              <Text id="txtVicariateNotes">{data.notes}</Text>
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
