import { useState } from 'react'
import { CalendarDays, Eye, Home, MapPin, UserCheck, UserRound, Users } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, Row, Show, Stack, StatCard, Text } from '@app/components/layout'
import { Alert, Avatar, Badge, Button, EmptyState, Icon, IconBadge, PageSpinner, PrimaryCard, SecondaryCard, Skeleton } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useMyHousehold, useMyHouseholdFamilies } from '../hooks/useMyHousehold'
import type { MyHouseholdFamily } from '../types/MyHousehold.types'
import { countLabel, membersOfFamily, myHouseholdAddress, myHouseholdStatusLabel, myHouseholdStatusTone } from '../utils/myHouseholdUtils'
import { HouseholdFamilyMembersDialog } from './partials/HouseholdFamilyMembersDialog'

const PAGE_TITLE = 'My Household'
/** How many member avatars a family card shows before "+N". */
const AVATARS_SHOWN = 5

/**
 * My Household (`/my-household`, menu "My Family", feature 313, script 906): for the Head of Household only (the menu and the API leave everyone else
 * out), read only. A summary card of the household (name, status, reference, address) with three figure tiles (Head Of Household, families, members), then one
 * card per current family of the household (bounded per household, bound in the browser) with its head, its members as avatars, the date it joined and
 * View Members, which lists a family's members with their relationship, head flags and status. Changes are made by the parish office on the Households page.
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

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description="The families of your household as held in the parish register." />
      <Alert tone="info" title="Read Only">You can see the families of the household you head. To add or remove a family, or to change any detail, contact the parish office.</Alert>
      <PrimaryCard id="sectionHouseholdSummary">
        <Stack gap={5}>
          <Row gap={4} justify="between" wrap>
            <Row gap={4} wrap>
              <IconBadge icon={<Icon as={Home} size="lg" />} size="xl" variant="gradient" shape="circle" />
              <Stack gap={2}>
                <Text id="txtHouseholdName" size="xl" weight="semibold" as="h2">{summary.name}</Text>
                <Row gap={2} wrap>
                  <Badge tone={myHouseholdStatusTone(summary.isActive)} dot>{summary.isActive ? 'Active Household' : 'Inactive Household'}</Badge>
                  <Show when={summary.isHead}><Badge tone="gold">You Are The Head Of Household</Badge></Show>
                </Row>
              </Stack>
            </Row>
            <Stack gap={1}>
              <Text size="xs" tone="muted">Household Reference</Text>
              <Text id="txtHouseholdReference" size="lg" weight="semibold" mono>{summary.code ?? '-'}</Text>
            </Stack>
          </Row>
          <Grid cols={3} gap={4}>
            <StatCard id="statHouseholdHead" label="Head Of Household" value={summary.headName ?? '-'} icon={<Icon as={UserCheck} />} />
            <StatCard id="statHouseholdFamilies" label="Families" value={countLabel(summary.familyCount, 'Family', 'Families')} icon={<Icon as={Users} />} />
            <StatCard id="statHouseholdMembers" label="Members" value={countLabel(summary.memberCount, 'Member', 'Members')} icon={<Icon as={UserRound} />} />
          </Grid>
          <Row gap={2} align="start">
            <Icon as={MapPin} size="sm" />
            <Fact id="txtHouseholdAddress" label="Address" value={myHouseholdAddress(summary)} />
          </Row>
        </Stack>
      </PrimaryCard>
      <PrimaryCard
        id="sectionHouseholdFamilies"
        title={<Row gap={2}><Icon as={Users} />Families</Row>}
        actions={<Badge tone="neutral">{countLabel(familyRows.length, 'Family', 'Families')}</Badge>}
      >
        <Show when={families.isLoading || families.isFetching}>
          <Grid cols={3} gap={4}><Skeleton /><Skeleton /><Skeleton /></Grid>
        </Show>
        <Show when={families.error}>
          <Alert tone="danger" title={PAGE_TITLE}>
            <Stack gap={2}>
              {errorMessage(families.error)}
              <Row><Button id="btnRetryHouseholdFamilies" size="sm" variant="outline" onClick={() => { void families.refetch() }}>Retry</Button></Row>
            </Stack>
          </Alert>
        </Show>
        <Show when={!families.isLoading && !families.isFetching && !families.error && familyRows.length === 0}>
          <EmptyState icon={<Icon as={Users} size="lg" />} title="No Families" description="The household has no current families." />
        </Show>
        <Show when={!families.isLoading && !families.isFetching && familyRows.length > 0}>
          <Grid id="lstHouseholdFamilies" cols={3} gap={4}>
            {familyRows.map((family) => {
              const members = membersOfFamily(memberRows, family.id)
              const hidden = members.length - AVATARS_SHOWN
              return (
                <SecondaryCard
                  key={family.id}
                  id={`cardHouseholdFamily${intToText(family.id)}`}
                  highlighted={family.isOwnFamily}
                  title={<Row gap={2} wrap>{family.name}<Show when={family.isOwnFamily}><Badge tone="info">Your Family</Badge></Show></Row>}
                  description={family.code ? `Family Ref ${family.code}` : undefined}
                  actions={<Badge tone={myHouseholdStatusTone(family.isActive)} dot>{myHouseholdStatusLabel(family.isActive)}</Badge>}
                  footer={
                    <Button id={`btnViewHouseholdFamilyMembers${intToText(family.id)}`} size="sm" variant="outline" startIcon={<Icon as={Eye} />} onClick={() => { setViewing(family) }}>View Members</Button>
                  }
                >
                  <Stack gap={4}>
                    <Grid cols={2} gap={3}>
                      <Fact label="Head Of Family" value={family.headName} />
                      <Fact label="Joined On" value={formatDate(family.joinedOn)} />
                    </Grid>
                    <Row gap={1} wrap>
                      <Icon as={CalendarDays} size="sm" />
                      <Text size="xs" tone="muted">{countLabel(family.memberCount, 'Member', 'Members')}</Text>
                    </Row>
                    <Row gap={1} wrap>
                      {members.slice(0, AVATARS_SHOWN).map((member) => <Avatar key={member.id} name={member.fullName} size="sm" />)}
                      <Show when={hidden > 0}><Badge tone="neutral">{`+${intToText(hidden)}`}</Badge></Show>
                    </Row>
                  </Stack>
                </SecondaryCard>
              )
            })}
          </Grid>
        </Show>
      </PrimaryCard>
      <HouseholdFamilyMembersDialog family={viewing} members={viewing ? membersOfFamily(memberRows, viewing.id) : []} onClose={() => { setViewing(null) }} />
    </Stack>
  )
  //#endregion
}
