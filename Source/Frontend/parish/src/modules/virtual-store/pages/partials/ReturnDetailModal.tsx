import { FigureBand } from '@app/components/portal'
import { useMemo } from 'react'
import { ClipboardList, Wallet, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useReturn } from '../../hooks/useStoreSales'
import type { StoreReturnLine } from '../../types/StoreSales.types'
import { STORE_PAYMENT_METHOD_LABEL, moneyText } from '../../utils/storeSalesUtils'
import { OrderSectionCard } from './OrderSectionCard'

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
            <OrderSectionCard id="cardReturnDetails" icon={ClipboardList} title="Return Details">
              <Grid cols={2} gap={4}>
                <Fact id="txtReturnReceipt" label="Receipt" value={data.header.receiptNumber} />
                <Fact id="txtReturnReason" label="Reason" value={data.header.reason} />
                <Fact id="txtReturnMethod" label="Refund Method" value={STORE_PAYMENT_METHOD_LABEL[data.header.refundMethod] ?? 'Other'} />
                <Fact id="txtReturnRecordedBy" label="Approved By" value={data.header.approvedByName} />
              </Grid>
            </OrderSectionCard>
            <FigureBand
              id="secReturnDetailModalFigures"
              items={[{ id: 'crdReturnDetailRefund', label: 'Refund', value: moneyText(data.header.refundAmount, null), icon: <Icon as={Wallet} />, tone: 'primary' }]}
            />
            <OrderSectionCard id="cardReturnItems" icon={ClipboardList} title="Items Returned">
              <DataTable id="tblReturnLines" level="secondary" columns={columns} data={data.lines} getRowId={(row) => String(row.returnLineId)} searchable={false} hidePrint initialPageSize={100} emptyTitle="No Items" emptyDescription="This return has no items." />
            </OrderSectionCard>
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
