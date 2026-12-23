import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { BarChartCard } from '@app/components/charts'
import { DataTable } from '@app/components/dataTable'
import { Grid, Stack, Text } from '@app/components/layout'
import { Alert, Badge, PageSpinner, SecondaryCard, SegmentedControl } from '@app/components/ui'
import { KpiCard } from '@app/components/workspace'
import { useHealthClergyCongregations, useHealthClergyPeople } from '../../hooks/useHealthDashboard'
import type { ClergyAssignmentGap, HealthPeriod, InstituteRow, MultipleParishRow } from '../../types/HealthDashboard.types'
import { formatCount } from '../../utils/dashboardUtils'
import { toDatums } from '../../utils/healthDashboardUtils'
import { ClergyAssignmentsModal } from './ClergyAssignmentsModal'
import { SeminariansView } from './SeminariansView'
import { StaffView } from './StaffView'
import { TransfersView } from './TransfersView'

type ClergyView = 'clergy' | 'men' | 'women' | 'seminarians' | 'transfers' | 'staff' | 'assignments'

const VIEWS = [
  { key: 'clergy', id: 'segClergyCategories', label: 'Clergy' },
  { key: 'men', id: 'segClergyMen', label: 'Religious Orders Men' },
  { key: 'women', id: 'segClergyWomen', label: 'Religious Orders Women' },
  { key: 'seminarians', id: 'segClergySeminarians', label: 'Seminarians' },
  { key: 'transfers', id: 'segClergyTransfers', label: 'Transfers' },
  { key: 'staff', id: 'segClergyStaff', label: 'Staff' },
  { key: 'assignments', id: 'segClergyAssignments', label: 'Assignments' },
] as const

const PAGE_SIZE = 5

export interface CongregationsClergyTabProps {
  period: HealthPeriod
  pageTitle: string
}

/**
 * Congregations & Clergy: the clergy categories (a category with no source says so), the religious orders of men and of women with the parishes, communities and members they serve, the seminarians in formation, the priest transfers, the staff of the diocese (an institute is not tied to one parish, so
 * its presence is a count of parishes it serves), and the assignments that need a look: parishes with no pastor and priests with more than one parish. A priest row opens his assignment history.
 */
export function CongregationsClergyTab({ period, pageTitle }: CongregationsClergyTabProps) {
  //#region States
  const [view, setView] = useState<ClergyView>('clergy')
  const [person, setPerson] = useState<{ personId: number | null; personName: string | null }>()
  //#endregion

  //#region Hooks
  const result = useHealthClergyCongregations(period, true)
  const people = useHealthClergyPeople(period, view === 'seminarians' || view === 'transfers' || view === 'staff')
  //#endregion

  //#region Columns
  const instituteColumns = useMemo<ColumnDef<InstituteRow>[]>(() => [
    { id: 'name', header: 'Institute', accessorKey: 'name' },
    { id: 'manageBy', header: 'Type', accessorKey: 'manageBy' },
    { id: 'parishes', header: 'Parishes Served', accessorKey: 'parishesServed' },
    { id: 'communities', header: 'Communities', accessorKey: 'communities' },
    { id: 'members', header: 'Members', accessorKey: 'members' },
    { id: 'status', header: 'Status', cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'}>{row.original.isActive ? 'Active' : 'Inactive'}</Badge> },
  ], [])
  const vacantColumns = useMemo<ColumnDef<ClergyAssignmentGap>[]>(() => [
    { id: 'parish', header: 'Parish Without A Pastor', accessorKey: 'parishName' },
    { id: 'note', header: 'Note', accessorFn: (row) => row.note ?? '-' },
  ], [])
  const multipleColumns = useMemo<ColumnDef<MultipleParishRow>[]>(() => [
    { id: 'person', header: 'Priest', accessorFn: (row) => row.personName ?? '-' },
    { id: 'count', header: 'Parishes', accessorKey: 'parishCount' },
  ], [])
  //#endregion

  //#region Render
  const data = result.data
  const peopleData = people.data
  const orders = view === 'women' ? 'Religious Women' : 'Religious Men'
  const orderRows = data?.institutes.rows.filter((row) => row.manageBy === orders) ?? []
  return (
    <Stack gap={3}>
      <SegmentedControl id="segClergyView" label="Clergy View" items={[...VIEWS]} value={view} onChange={setView} />
      {result.isError ? <Alert tone="danger" title={pageTitle}>{errorMessage(result.error)}</Alert> : null}
      {people.isError ? <Alert tone="danger" title={pageTitle}>{errorMessage(people.error)}</Alert> : null}
      {result.isLoading || people.isLoading ? <PageSpinner /> : null}
      {data && view === 'clergy' ? (
        <Grid cols={4} gap={3}>
          {data.clergy.byCategory.map((category) => (
            <KpiCard key={category.key} id={`crdClergy${category.key.charAt(0).toUpperCase()}${category.key.slice(1)}`} label={category.label} description={category.available ? undefined : (category.missingSource ?? undefined)} value={category.available && category.count !== null ? formatCount(category.count) : '-'} zero={!category.available || category.count === 0} icon={<Text as="span" size="sm" weight="bold">#</Text>} tone={category.available ? 'primary' : undefined} actions={category.available ? undefined : <Text size="xs" tone="muted">{category.missingSource ?? 'No data source'}</Text>} />
          ))}
        </Grid>
      ) : null}
      {data && (view === 'men' || view === 'women') ? (
        <Grid cols="2-1" gap={3}>
          <SecondaryCard title={view === 'women' ? 'Religious Orders Women' : 'Religious Orders Men'}>
            <DataTable id="tblHealthInstitutes" level="secondary" embedded columns={instituteColumns} data={orderRows} getRowId={(row) => String(row.id)} searchable={false} hidePrint columnMenu={false} initialPageSize={PAGE_SIZE} emptyTitle="No Religious Institutes" />
          </SecondaryCard>
          <BarChartCard title="Parishes Served By Institute" data={toDatums(orderRows.map((row) => ({ name: row.name, count: row.parishesServed })))} height={190} emptyTitle="No Presence Recorded" />
        </Grid>
      ) : null}
      {peopleData && view === 'seminarians' ? <SeminariansView seminarians={peopleData.seminarians} /> : null}
      {peopleData && view === 'transfers' ? <TransfersView transfers={peopleData.transfers} onOpenPriest={(row) => { setPerson({ personId: row.personId, personName: row.priestName }) }} /> : null}
      {peopleData && view === 'staff' ? <StaffView staff={peopleData.staff} /> : null}
      {data && view === 'assignments' ? (
        <Grid cols={2} gap={3}>
          <SecondaryCard title="Vacant Pastoral Assignments"><DataTable id="tblVacantAssignments" level="secondary" embedded columns={vacantColumns} data={data.clergy.vacantAssignments} getRowId={(row) => String(row.parishId)} searchable={false} hidePrint columnMenu={false} initialPageSize={PAGE_SIZE} emptyTitle="No Vacant Assignments" /></SecondaryCard>
          <SecondaryCard title="Priests With More Than One Parish">
            <DataTable id="tblMultipleParishes" level="secondary" embedded columns={multipleColumns} data={data.clergy.multipleParish} getRowId={(row) => String(row.personId ?? row.personName)} searchable={false} hidePrint columnMenu={false} initialPageSize={PAGE_SIZE} onRowClick={(row) => { if (row.personId !== null) setPerson({ personId: row.personId, personName: row.personName }) }} emptyTitle={data.canSeePeople === false ? 'Person Details Are Not Shown For Your Role' : 'No Multiple Assignments'} />
          </SecondaryCard>
        </Grid>
      ) : null}
      <ClergyAssignmentsModal personId={person?.personId ?? undefined} personName={person?.personName ?? null} period={period} pageTitle={pageTitle} onClose={() => { setPerson(undefined) }} />
    </Stack>
  )
  //#endregion
}
