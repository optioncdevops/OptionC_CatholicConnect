import { useMemo } from 'react'
import { X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useReturn } from '../../hooks/useStoreSales'
import type { StoreReturnLine } from '../../types/StoreSales.types'
import { STORE_PAYMENT_METHOD_LABEL, moneyText } from '../../utils/storeSalesUtils'

export interface ReturnDetailModalProps {
  /** The return to show; undefined keeps the dialog closed. */
  returnId: number | undefined
  pageTitle: string
  onClose: () => void
}

/** One return on screen: the receipt it belongs to, the reason, the refund method and amount, who recorded it, and the items taken back with their refund and whether they went back into stock. */
export function ReturnDetailModal({ returnId, pageTitle, onClose }: ReturnDetailModalProps) {
  //#region Hooks
  const { data, isLoading, error } = useReturn(returnId)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreReturnLine>[]>(() => [
    { id: 'item', header: 'Item Name', accessorFn: (row) => (row.itemCode ? `${row.itemCode} - ${row.itemName}` : row.itemName), enableSorting: false },
    { id: 'quantity', header: 'Quantity', accessorKey: 'quantity', enableSorting: false },
    { id: 'refund', header: 'Refund', accessorFn: (row) => moneyText(row.refundAmount, null), enableSorting: false },
    { id: 'restock', header: 'Back In Stock', accessorFn: (row) => row.restock, cell: ({ row }) => <Badge tone={row.original.restock ? 'success' : 'neutral'}>{row.original.restock ? 'Yes' : 'No'}</Badge>, enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgReturnDetail"
      open={returnId !== undefined}
      onClose={onClose}
      size="lg"
      title="Return"
      description={data ? `${data.header.returnNumber} On ${formatDate(data.header.returnDate)}` : undefined}
      footer={(
        <Row gap={2} justify="end">
          <Button id="btnCloseReturnDetail" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>
        </Row>
      )}
    >
      <Show when={isLoading}><PageSpinner /></Show>
      <Show when={error}><Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert></Show>
      <Show when={data}>
        {data ? (
          <Stack gap={4}>
            <Stack gap={1}>
              <Text id="txtReturnReceipt">{`Receipt: ${data.header.receiptNumber}`}</Text>
              <Text id="txtReturnReason">{`Reason: ${data.header.reason}`}</Text>
              <Text id="txtReturnMethod">{`Refund Method: ${STORE_PAYMENT_METHOD_LABEL[data.header.refundMethod] ?? 'Other'}`}</Text>
              <Text id="txtReturnAmount" weight="bold">{`Refund: ${moneyText(data.header.refundAmount, null)}`}</Text>
              <Text id="txtReturnRecordedBy" tone="muted">{`Approved By ${data.header.approvedByName ?? '-'}`}</Text>
            </Stack>
            <DataTable id="tblReturnLines" level="secondary" columns={columns} data={data.lines} getRowId={(row) => String(row.returnLineId)} searchable={false} hidePrint initialPageSize={100} emptyTitle="No Items" emptyDescription="This return has no items." />
            <Show when={data.header.notes}>
              <Text id="txtReturnNotes" tone="muted">{data.header.notes}</Text>
            </Show>
          </Stack>
        ) : null}
      </Show>
    </Modal>
  )
  //#endregion
}
