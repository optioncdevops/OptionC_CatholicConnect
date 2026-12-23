import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { BarChartCard } from '@app/components/charts'
import { DataTable } from '@app/components/dataTable'
import { Grid } from '@app/components/layout'
import { SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import type { HealthClergyPeople, SeminarianRow } from '../../types/HealthDashboard.types'
import { toDatums } from '../../utils/healthDashboardUtils'

const PAGE_SIZE = 5

export interface SeminariansViewProps {
  seminarians: HealthClergyPeople['seminarians']
}

/** Seminarians: the men in formation for the diocese (year of formation, seminary, sponsoring parish and expected ordination) and how many are in each year of formation. */
export function SeminariansView({ seminarians }: SeminariansViewProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<SeminarianRow>[]>(() => [
    { id: 'name', header: 'Seminarian', accessorKey: 'name' },
    { id: 'formationYear', header: 'Year Of Formation', accessorKey: 'formationYear' },
    { id: 'seminary', header: 'Seminary', accessorKey: 'seminary' },
    { id: 'sponsoringParish', header: 'Sponsoring Parish', accessorFn: (row) => row.sponsoringParish ?? '-' },
    { id: 'expectedOrdination', header: 'Expected Ordination', accessorFn: (row) => (row.expectedOrdination ? formatDate(row.expectedOrdination) : '-') },
  ], [])
  //#endregion

  //#region Render
  return (
    <Grid cols="2-1" gap={3}>
      <SecondaryCard title="Seminarians">
        <DataTable id="tblSeminarians" level="secondary" embedded columns={columns} data={seminarians.rows} getRowId={(row) => String(row.id)} searchable={false} hidePrint columnMenu={false} initialPageSize={PAGE_SIZE} emptyTitle="No Seminarians" />
      </SecondaryCard>
      <BarChartCard title="Seminarians By Year Of Formation" data={toDatums(seminarians.byYear)} height={190} emptyTitle="No Seminarians" />
    </Grid>
  )
  //#endregion
}
