import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useMyReturns } from '../../hooks/useStoreOrders'
import type { StoreMyReturnRow } from '../../types/StoreOrders.types'
import { toMyReturnQuery } from '../../utils/storeOrdersUtils'
import { STORE_PAYMENT_METHOD_LABEL, moneyText } from '../../utils/storeSalesUtils'

export interface MyReturnsTabProps {
  pageTitle: string
}

/** My Returns (read only): the returns the parish office recorded against the receipts of the signed-in member, newest first. */
export function MyReturnsTab({ pageTitle }: MyReturnsTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useMyReturns(toMyReturnQuery(state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreMyReturnRow>[]>(() => [
    { id: 'number', header: 'Return Number', accessorKey: 'returnNumber' },
    { id: 'date', header: 'Date', accessorFn: (row) => formatDate(row.returnDate) },
    { id: 'receipt', header: 'Receipt Number', accessorKey: 'receiptNumber', enableSorting: false },
    { id: 'items', header: 'Items', accessorKey: 'unitCount', enableSorting: false },
    { id: 'reason', header: 'Reason', accessorKey: 'reason', enableSorting: false },
    { id: 'method', header: 'Refund Method', accessorFn: (row) => STORE_PAYMENT_METHOD_LABEL[row.refundMethod] ?? '-', enableSorting: false },
    { id: 'amount', header: 'Refund', accessorFn: (row) => moneyText(row.refundAmount, null) },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMyReturns"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.returnId)}
        loading={isLoading || isFetching}
        emptyTitle="No Returns Found"
        emptyDescription="Returns recorded against your receipts appear here."
        hidePrint
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
