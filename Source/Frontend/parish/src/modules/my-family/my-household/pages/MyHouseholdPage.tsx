import { useState } from 'react'
import { Eye, Home, MapPin, UserCheck, UserRound, Users } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, PageHeader, Row, Show, Stack, MetricBar } from '@app/components/layout'
import { BentoCell, BentoGrid, DefinitionGrid, IdentityHero, MetricCard, PanelBody, PortalCard } from '@app/components/portal'
import { Alert, Avatar, Badge, Button, EmptyState, Icon, PageSpinner, Skeleton } from '@app/components/ui'
import { RowList, SectionPanel } from '@app/components/workspace'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useMyHousehold, useMyHouseholdFamilies } from '../hooks/useMyHousehold'
import type { MyHouseholdFamily } from '../types/MyHousehold.types'
import { countLabel, membersOfFamily, myHouseholdAddress, myHouseholdStatusLabel, myHouseholdStatusTone } from '../utils/myHouseholdUtils'
import { HouseholdFamilyMembersDialog } from './partials/HouseholdFamilyMembersDialog'

const PAGE_TITLE = 'My Household'

/**
 * My Household (`/my-household`, menu "My Family", feature 313, script 906): for the Head of Household only (the menu and the API leave everyone else
 * out), read only. Laid out like the Family Profile (the same portal cards): a summary card (the household name with its status chips, the reference and
 * the address) beside a Household At A Glance card (families and members), the Household Details, then one row per current family of the household
 * (bounded per household, bound in the browser) with its head, its members and View Members, which lists a family's members with their relationship,
 * head flags and status. Changes are made by the parish office on the Households page.
 */
export default function MyHouseholdPage() {
  //#region Hooks
  const household = useMyHousehold()
  const families = useMyHouseholdFamilies()
  //#endregion

  //#region States
  const [viewing, setViewing] = useState<MyHouseholdFamily | null>(null)
  //#endregion

  //#region Render
  if (household.isLoading) return <PageSpinner />
  if (household.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(household.error)}</Alert>
  if (!household.data) return <Alert tone="info" title={PAGE_TITLE}>Your family does not belong to a household.</Alert>

  const summary = household.data
  const familyRows = families.data?.families ?? []
  const memberRows = families.data?.members ?? []
  const loadingFamilies = families.isLoading || families.isFetching

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description="The families of your household as held in the parish register." />
      <Alert tone="info" title="Read Only">You can see the families of the household you head. To add or remove a family, or to change any detail, contact the parish office.</Alert>
      <SectionPanel>
        <PanelBody>
          <BentoGrid>
            <BentoCell span={7}>
              <IdentityHero
                id="sectionHouseholdSummary"
                name={summary.name}
                eyebrow={`Household Reference ${summary.code ?? '-'}`}
                leading={<Icon as={Home} size="xl" />}
                place={myHouseholdAddress(summary)}
                placeIcon={<Icon as={MapPin} size="sm" />}
              >
                <Badge tone={myHouseholdStatusTone(summary.isActive)} dot>{summary.isActive ? 'Active Household' : 'Inactive Household'}</Badge>
                <Show when={summary.isHead}><Badge tone="gold">You Are The Head Of Household</Badge></Show>
              </IdentityHero>
            </BentoCell>
            <BentoCell span={5}>
              <PortalCard id="cardHouseholdGlance" title="Household At A Glance" icon={<Icon as={Home} size="md" />}>
                <MetricBar>
                  <MetricCard id="crdHouseholdFamilies" label="Families" value={intToText(summary.familyCount)} zero={summary.familyCount === 0} icon={<Icon as={Users} size="md" />} />
                  <MetricCard id="crdHouseholdMembers" label="Members" value={intToText(summary.memberCount)} zero={summary.memberCount === 0} icon={<Icon as={UserRound} size="md" />} />
                </MetricBar>
              </PortalCard>
            </BentoCell>

            <BentoCell span={12}>
              <PortalCard id="sectionHouseholdDetails" title="Household Details" icon={<Icon as={UserCheck} size="md" />}>
                <DefinitionGrid
                  columns={3}
                  items={[
                    { id: 'txtHouseholdName', label: 'Household Name', value: summary.name },
                    { id: 'txtHouseholdReference', label: 'Household Reference', value: summary.code },
                    { id: 'txtHeadOfHousehold', label: 'Head Of Household', value: summary.headName },
                    { id: 'txtHouseholdAddress', label: 'Address', value: myHouseholdAddress(summary) },
                    { id: 'txtHouseholdStatus', label: 'Status', value: <Badge tone={myHouseholdStatusTone(summary.isActive)} dot>{myHouseholdStatusLabel(summary.isActive)}</Badge> },
                    { id: 'txtHouseholdJoinedOn', label: 'Family Joined On', value: formatDate(summary.joinedOn) },
                  ]}
                />
              </PortalCard>
            </BentoCell>

            <BentoCell span={12}>
              <PortalCard id="sectionHouseholdFamilies" title="Families" icon={<Icon as={Users} size="md" />}>
                <Show when={loadingFamilies}>
                  <Grid cols={3}><Skeleton /><Skeleton /><Skeleton /></Grid>
                </Show>
                <Show when={!loadingFamilies && families.error}>
                  <Alert tone="danger" title={PAGE_TITLE}>
                    <Stack gap={2}>
                      {errorMessage(families.error)}
                      <Row><Button id="btnRetryHouseholdFamilies" size="sm" variant="outline" onClick={() => { void families.refetch() }}>Retry</Button></Row>
                    </Stack>
                  </Alert>
                </Show>
                <Show when={!loadingFamilies && !families.error && familyRows.length === 0}>
                  <EmptyState compact title="No Families" description="The household has no current families." icon={<Icon as={Users} size="md" />} />
                </Show>
                <Show when={!loadingFamilies && familyRows.length > 0}>
                  <RowList
                    id="tblHouseholdFamilies"
                    items={familyRows.map((family) => ({
                      id: intToText(family.id),
                      leading: <Avatar name={family.name} size="md" />,
                      primary: family.name,
                      secondary: `Head of family: ${family.headName ?? '-'} · ${countLabel(membersOfFamily(memberRows, family.id).length || family.memberCount, 'Member', 'Members')} · Joined ${formatDate(family.joinedOn)}`,
                      action: (
                        <Row gap={1} wrap>
                          <Show when={family.isOwnFamily}><Badge tone="info">Your Family</Badge></Show>
                          <Badge tone={myHouseholdStatusTone(family.isActive)} dot>{myHouseholdStatusLabel(family.isActive)}</Badge>
                          <Button id={`btnViewHouseholdFamilyMembers${intToText(family.id)}`} size="sm" variant="outline" startIcon={<Icon as={Eye} />} onClick={() => { setViewing(family) }}>View Members</Button>
                        </Row>
                      ),
                    }))}
                  />
                </Show>
              </PortalCard>
            </BentoCell>
          </BentoGrid>
        </PanelBody>
      </SectionPanel>
      <HouseholdFamilyMembersDialog family={viewing} members={viewing ? membersOfFamily(memberRows, viewing.id) : []} onClose={() => { setViewing(null) }} />
    </Stack>
  )
  //#endregion
}
