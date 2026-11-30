import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { Badge } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/money'
import type { Instalment } from '../../types/Giving.types'
import { orDash, paymentStatusTone } from '../../utils/givingUtils'

interface InstalmentsTableProps {
  /** The schedule the instalments belong to (part of the table id). */
  scheduleId: number
  /** Every instalment of the schedule, by date (a bounded list: the API sends them with the page). */
  instalments: Instalment[]
}

/** The instalments of one schedule, shown under its row when expanded (legacy grouped rows): date, amount, payment status, failed reason. */
export function InstalmentsTable({ scheduleId, instalments }: InstalmentsTableProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<Instalment>[]>(() => [
    { id: 'transactionOn', header: 'Instalment Date', accessorFn: (row) => formatDate(row.transactionOn) },
    { id: 'amount', header: 'Amount', accessorFn: (row) => formatMoney(row.amount), meta: { align: 'right' } },
    {
      id: 'status',
      header: 'Payment Status',
      accessorFn: (row) => row.statusName,
      cell: ({ row }) => <Badge tone={paymentStatusTone(row.original.paymentStatusId)}>{orDash(row.original.statusName)}</Badge>,
    },
    { id: 'failedReason', header: 'Failed Reason', accessorFn: (row) => orDash(row.failedReason), enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <DataTable
      level="secondary"
      id={`tblInstalments${String(scheduleId)}`}
      columns={columns}
      data={instalments}
      getRowId={(row) => String(row.donationId)}
      searchable={false}
      columnMenu={false}
      emptyTitle="No Instalments Found"
    />
  )
  //#endregion
}
