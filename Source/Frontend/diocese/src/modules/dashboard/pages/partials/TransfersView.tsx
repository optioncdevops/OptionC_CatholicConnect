import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { ArrowRightLeft, CalendarCheck, CalendarClock } from '@app/components/icons/fontAwesome'
import { Grid, Stack } from '@app/components/layout'
import { Badge, Icon, SecondaryCard, type BadgeTone } from '@app/components/ui'
import { KpiCard } from '@app/components/workspace'
import { formatDate } from '@app/utilities/dateFormat'
import type { HealthClergyPeople, TransferRow, TransferStatus } from '../../types/HealthDashboard.types'
import { formatCount } from '../../utils/dashboardUtils'

const PAGE_SIZE = 5

const STATUS_TONE: Record<TransferStatus, BadgeTone> = { Completed: 'success', Pending: 'warning', Planned: 'info' }

export interface TransfersViewProps {
  transfers: HealthClergyPeople['transfers']
  /** Opens the assignment history of the priest of a row. */
  onOpenPriest: (row: TransferRow) => void
}

/** Transfers: the priest transfers of the year as events (from parish, to parish, effective date and status), with the completed, pending and planned counts. A row opens the assignment history of the priest. */
export function TransfersView({ transfers, onOpenPriest }: TransfersViewProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<TransferRow>[]>(() => [
    { id: 'priestName', header: 'Priest', accessorFn: (row) => row.priestName ?? '-' },
    { id: 'fromParish', header: 'From', accessorFn: (row) => row.fromParish ?? '-' },
    { id: 'toParish', header: 'To', accessorFn: (row) => row.toParish ?? '-' },
    { id: 'effectiveOn', header: 'Effective', accessorFn: (row) => formatDate(row.effectiveOn) },
    { id: 'status', header: 'Status', cell: ({ row }) => <Badge tone={STATUS_TONE[row.original.status]}>{row.original.status}</Badge> },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <Grid cols={3} gap={3}>
        <KpiCard id="crdTransfersCompleted" label="Completed" value={formatCount(transfers.completed)} zero={transfers.completed === 0} icon={<Icon as={CalendarCheck} />} tone="success" />
        <KpiCard id="crdTransfersPending" label="Pending" value={formatCount(transfers.pending)} zero={transfers.pending === 0} icon={<Icon as={ArrowRightLeft} />} tone="warning" />
        <KpiCard id="crdTransfersPlanned" label="Planned" value={formatCount(transfers.planned)} zero={transfers.planned === 0} icon={<Icon as={CalendarClock} />} tone="info" />
      </Grid>
      <SecondaryCard title="Priest Transfers">
        <DataTable id="tblTransfers" level="secondary" embedded columns={columns} data={transfers.rows} getRowId={(row) => String(row.id)} searchable={false} hidePrint columnMenu={false} initialPageSize={PAGE_SIZE} onRowClick={(row) => { if (row.personId !== null) onOpenPriest(row) }} emptyTitle="No Transfers" />
      </SecondaryCard>
    </Stack>
  )
  //#endregion
}
