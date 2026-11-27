import { useCallback, useMemo, useState } from 'react'
import { Eye, Printer } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useMyReceipts } from '../../hooks/useStoreOrders'
import type { StoreMyReceiptRow } from '../../types/StoreOrders.types'
import { STORE_SALES_PATHS, STORE_SALE_STATUS_VIEW, moneyText } from '../../utils/storeSalesUtils'
import { STORE_PATHS } from '../../utils/virtualStoreUtils'
import { toMyReceiptQuery } from '../../utils/storeOrdersUtils'
import { SaleReceiptModal } from './SaleReceiptModal'

export interface MyReceiptsTabProps {
  pageTitle: string
}

/** My Receipts: the receipts of the sales recorded for the signed-in member (an order collected at the office makes one), newest first, with the receipt on screen and its print page. */
export function MyReceiptsTab({ pageTitle }: MyReceiptsTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [saleId, setSaleId] = useState<number>()
  const { data, isLoading, isFetching, error } = useMyReceipts(toMyReceiptQuery(state))
  //#endregion

  //#region Handlers
  const print = useCallback((id: number) => { void navigate(STORE_SALES_PATHS.print, { state: { saleId: id, backTo: STORE_PATHS.list, mine: true } }) }, [navigate])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreMyReceiptRow>[]>(() => [
    { id: 'receipt', header: 'Receipt Number', accessorKey: 'receiptNumber' },
    { id: 'date', header: 'Date', accessorFn: (row) => formatDate(row.saleDate) },
    { id: 'order', header: 'Order Number', accessorFn: (row) => row.orderNumber ?? '-', enableSorting: false },
    { id: 'items', header: 'Items', accessorKey: 'itemCount', enableSorting: false },
    { id: 'total', header: 'Total', accessorFn: (row) => moneyText(row.total, row.currency) },
    { id: 'status', header: 'Status', enableSorting: false, accessorFn: (row) => row.status, cell: ({ row }) => <Badge tone={STORE_SALE_STATUS_VIEW[row.original.status]?.tone ?? 'neutral'}>{STORE_SALE_STATUS_VIEW[row.original.status]?.label ?? '-'}</Badge> },
    actionsColumn<StoreMyReceiptRow>((row) => [
      { key: 'view', id: 'menuItemViewMyReceipt', label: 'View Receipt', icon: <Icon as={Eye} />, onSelect: () => { setSaleId(row.saleId) } },
      { key: 'print', id: 'menuItemPrintMyReceipt', label: 'Print Receipt', icon: <Icon as={Printer} />, onSelect: () => { print(row.saleId) } },
    ], (row) => row.receiptNumber),
  ], [print])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMyReceipts"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.saleId)}
        loading={isLoading || isFetching}
        emptyTitle="No Receipts Found"
        emptyDescription="A receipt appears here after you collect and pay for an order at the parish office."
        hidePrint
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <SaleReceiptModal saleId={saleId} pageTitle={pageTitle} mine onPrint={print} onClose={() => { setSaleId(undefined) }} />
    </Stack>
  )
  //#endregion
}
