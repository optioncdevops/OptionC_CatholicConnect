import { useCallback, useMemo } from 'react'
import { Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Stack, Text } from '@app/components/layout'
import { Badge, Icon } from '@app/components/ui'
import { useSaveCartLine } from '../../hooks/useStoreOrders'
import type { StoreCartLine } from '../../types/StoreOrders.types'
import { moneyText } from '../../utils/storeSalesUtils'
import { STORE_CART_PROBLEM } from '../../validators/StoreOrders.validator'
import { CartQuantityCell } from './CartQuantityCell'

export interface CartLinesTableProps {
  lines: StoreCartLine[]
  currency: string | null
  pageTitle: string
}

/** The items in the cart: the item with its price and what is available, a quantity box with Update Quantity, the line total and Remove Item. A line that cannot be ordered, or has more than is available, is flagged. */
export function CartLinesTable({ lines, currency, pageTitle }: CartLinesTableProps) {
  //#region Hooks
  const saveLine = useSaveCartLine()
  //#endregion

  //#region Handlers
  const saveMutate = saveLine.mutateAsync
  const remove = useCallback(async (line: StoreCartLine) => {
    try {
      notify.result(pageTitle, await saveMutate({ itemId: line.itemId, quantity: 0 }))
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }, [pageTitle, saveMutate])
  //#endregion

  //#region Columns
  const removing = saveLine.isPending
  const columns = useMemo<ColumnDef<StoreCartLine>[]>(() => [
    actionsColumn<StoreCartLine>((row) => [{ key: 'remove', id: 'btnRemoveCartLine', label: 'Remove Item', icon: <Icon as={Trash2} />, tone: 'danger', disabled: removing, onSelect: () => { void remove(row) } }], (row) => row.itemName),
    {
      id: 'item',
      header: 'Item Name',
      accessorFn: (row) => (row.itemCode ? `${row.itemCode} - ${row.itemName}` : row.itemName),
      enableSorting: false,
      cell: ({ row }) => (
        <Stack gap={1}>
          <Text id={`txtCartLineName${String(row.original.itemId)}`} weight="semibold">{row.original.itemCode ? `${row.original.itemCode} - ${row.original.itemName}` : row.original.itemName}</Text>
          {row.original.problem === STORE_CART_PROBLEM.notOrderable ? <Badge tone="danger">This Item Can No Longer Be Ordered. Remove It To Place The Order.</Badge> : null}
          {row.original.problem === STORE_CART_PROBLEM.notEnough ? <Badge tone="warning">Not Enough Available. Lower The Quantity To Place The Order.</Badge> : null}
        </Stack>
      ),
    },
    { id: 'price', header: 'Unit Price', accessorFn: (row) => moneyText(row.unitPrice, currency), enableSorting: false },
    { id: 'available', header: 'Available', accessorKey: 'available', enableSorting: false },
    { id: 'quantity', header: 'Quantity', accessorKey: 'quantity', enableSorting: false, cell: ({ row }) => <CartQuantityCell line={row.original} pageTitle={pageTitle} /> },
    { id: 'total', header: 'Line Total', accessorFn: (row) => moneyText(row.lineSubtotal, currency), enableSorting: false },
  ], [currency, pageTitle, remove, removing])
  //#endregion

  //#region Render
  return <DataTable id="tblCartLines" level="secondary" columns={columns} data={lines} getRowId={(row) => String(row.itemId)} searchable={false} columnMenu={false} hidePrint initialPageSize={100} emptyTitle="Your Cart Is Empty" emptyDescription="Add items from the Shop tab." />
  //#endregion
}
