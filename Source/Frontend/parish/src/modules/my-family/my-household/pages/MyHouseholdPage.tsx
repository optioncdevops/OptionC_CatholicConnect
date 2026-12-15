import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { Eye, Home, Users } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { actionsColumn, DataTable } from '@app/components/dataTable'
import { PageHeader, ProfileHero, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useMyHousehold, useMyHouseholdFamilies } from '../hooks/useMyHousehold'
import type { MyHouseholdFamily } from '../types/MyHousehold.types'
import { countLabel, membersOfFamily, myHouseholdAddress, myHouseholdStatusLabel, myHouseholdStatusTone } from '../utils/myHouseholdUtils'
import { HouseholdFamilyMembersDialog } from './partials/HouseholdFamilyMembersDialog'

const PAGE_TITLE = 'My Household'

/**
 * My Household (`/my-household`, menu "My Family", feature 313, script 906): for the Head of Household only (the menu and the API leave everyone else
 * out), read only. A summary card of the household (reference, Head of Household, families, members, address), then the current families of the household
 * (bounded per household, bound in the browser) with View Members, which lists a family's members with their relationship, head flags and status. Changes
 * are made by the parish office on the Households page.
 */
export default function MyHouseholdPage() {
  //#region Hooks
  const household = useMyHousehold()
  const families = useMyHouseholdFamilies()
  //#endregion

  //#region States
  const [viewing, setViewing] = useState<MyHouseholdFamily | null>(null)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MyHouseholdFamily>[]>(() => [
    actionsColumn<MyHouseholdFamily>((row) => [
      { key: 'members', id: 'menuItemViewHouseholdFamilyMembers', label: 'View Members', icon: <Icon as={Eye} />, onSelect: () => { setViewing(row) } },
    ], (row) => row.name),
    { id: 'code', header: 'Family Ref', accessorFn: (row) => row.code ?? '-' },
    { id: 'name', header: 'Family Name', accessorKey: 'name', cell: ({ row }) => (
      <Row gap={2} wrap>
        {row.original.name}
        <Show when={row.original.isOwnFamily}><Badge tone="info">Your Family</Badge></Show>
      </Row>
    ) },
    { id: 'headName', header: 'Head Of Family', accessorFn: (row) => row.headName ?? '-' },
    { id: 'memberCount', header: 'Members', accessorKey: 'memberCount', meta: { align: 'right' } },
    { id: 'joinedOn', header: 'Joined On', accessorFn: (row) => formatDate(row.joinedOn) },
    { id: 'status', header: 'Status', accessorFn: (row) => myHouseholdStatusLabel(row.isActive), cell: ({ row }) => <Badge tone={myHouseholdStatusTone(row.original.isActive)} dot>{myHouseholdStatusLabel(row.original.isActive)}</Badge> },
  ], [])
  //#endregion

  //#region Render
  if (household.isLoading) return <PageSpinner />
  if (household.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(household.error)}</Alert>
  if (!household.data) return <Alert tone="info" title={PAGE_TITLE}>Your family does not belong to a household.</Alert>

  const summary = household.data
  const familyRows = families.data?.families ?? []

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description="The families of your household as held in the parish register." />
      <Alert tone="info" title="Read Only">You can see the families of the household you head. To add or remove a family, or to change any detail, contact the parish office.</Alert>
      <ProfileHero
        id="sectionHouseholdSummary"
        title={summary.name}
        avatar={<Icon as={Home} size="xl" />}
        badges={
          <>
            <Badge tone={myHouseholdStatusTone(summary.isActive)} dot>{summary.isActive ? 'Active Household' : 'Inactive Household'}</Badge>
            <Show when={summary.isHead}><Badge tone="gold">You Are The Head Of Household</Badge></Show>
          </>
        }
        referenceLabel="Household Reference"
        referenceValue={summary.code ?? '-'}
        referenceId="txtHouseholdReference"
        facts={[
          { label: 'Head Of Household', value: summary.headName ?? '-' },
          { label: 'Families', value: countLabel(summary.familyCount, 'Family', 'Families') },
          { label: 'Members', value: countLabel(summary.memberCount, 'Member', 'Members') },
          { label: 'Address', value: myHouseholdAddress(summary) },
        ]}
      />
      <PrimaryCard id="sectionHouseholdFamilies" title={<Row gap={2}><Icon as={Users} />Families</Row>} actions={<Text tone="muted" size="sm">{countLabel(familyRows.length, 'Family', 'Families')}</Text>}>
        <DataTable
          id="tblHouseholdFamilies"
          embedded
          columns={columns}
          data={familyRows}
          getRowId={(row) => String(row.id)}
          loading={families.isLoading || families.isFetching}
          error={families.error ? errorMessage(families.error) : null}
          onRetry={() => { void families.refetch() }}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Families"
          emptyDescription="The household has no current families."
        />
      </PrimaryCard>
      <HouseholdFamilyMembersDialog family={viewing} members={viewing ? membersOfFamily(families.data?.members ?? [], viewing.id) : []} onClose={() => { setViewing(null) }} />
    </Stack>
  )
  //#endregion
}
