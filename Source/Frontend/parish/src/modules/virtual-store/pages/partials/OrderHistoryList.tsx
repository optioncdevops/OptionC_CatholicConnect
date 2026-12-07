import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import type { StoreOfficeOrderHistory, StoreOrderHistory } from '../../types/StoreOrders.types'

export interface OrderHistoryListProps {
  history: (StoreOrderHistory | StoreOfficeOrderHistory)[]
}

/** The steps of an order, oldest first: the status it moved to, when, who made the change (office only) and the note. */
export function OrderHistoryList({ history }: OrderHistoryListProps) {
  //#region Columns
  const byOffice = history.some((step) => 'changedByName' in step)
  const columns = useMemo<ColumnDef<StoreOrderHistory | StoreOfficeOrderHistory>[]>(() => {
    const list: ColumnDef<StoreOrderHistory | StoreOfficeOrderHistory>[] = [
      { id: 'status', header: 'Status', accessorKey: 'toStatusName', enableSorting: false },
      { id: 'changedAt', header: 'Changed On', accessorFn: (row) => formatUtcDateTime(row.changedAt), enableSorting: false },
    ]
    if (byOffice) list.push({ id: 'changedBy', header: 'Changed By', accessorFn: (row) => ('changedByName' in row ? row.changedByName : null) ?? '-', enableSorting: false })
    list.push({ id: 'note', header: 'Note', accessorFn: (row) => row.note ?? '-', enableSorting: false })
    return list
  }, [byOffice])
  //#endregion

  //#region Render
  return <DataTable id="tblOrderHistory" embedded columns={columns} data={history} getRowId={(row) => String(row.historyId)} searchable={false} columnMenu={false} hidePrint initialPageSize={100} emptyTitle="No History" emptyDescription="This order has no history yet." />
  //#endregion
}
