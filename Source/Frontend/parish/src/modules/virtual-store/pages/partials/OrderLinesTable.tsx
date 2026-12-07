import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import type { StoreOrderLine } from '../../types/StoreOrders.types'
import { moneyText } from '../../utils/storeSalesUtils'

export interface OrderLinesTableProps {
  lines: StoreOrderLine[]
  currency: string | null
}

/** The lines of an order with the price and the tax saved when it was placed. */
export function OrderLinesTable({ lines, currency }: OrderLinesTableProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<StoreOrderLine>[]>(() => [
    { id: 'item', header: 'Item Name', accessorFn: (row) => (row.itemCode ? `${row.itemCode} - ${row.itemName}` : row.itemName), enableSorting: false },
    { id: 'quantity', header: 'Quantity', accessorKey: 'quantity', enableSorting: false },
    { id: 'price', header: 'Unit Price', accessorFn: (row) => moneyText(row.unitPrice, currency), enableSorting: false },
    { id: 'tax', header: 'Tax', accessorFn: (row) => moneyText(row.taxAmount, currency), enableSorting: false },
    { id: 'total', header: 'Line Total', accessorFn: (row) => moneyText(row.lineTotal, currency), enableSorting: false },
  ], [currency])
  //#endregion

  //#region Render
  return <DataTable id="tblOrderLines" embedded columns={columns} data={lines} getRowId={(row) => String(row.orderLineId)} searchable={false} columnMenu={false} hidePrint initialPageSize={100} emptyTitle="No Items" emptyDescription="This order has no items." />
  //#endregion
}
