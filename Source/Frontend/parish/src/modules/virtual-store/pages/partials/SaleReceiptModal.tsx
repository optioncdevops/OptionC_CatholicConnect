import { FigureBand } from '@app/components/portal'
import { useMemo } from 'react'
import { ClipboardList, Layers, Printer, Tag, Undo2, Wallet, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useMyReceipt } from '../../hooks/useStoreOrders'
import { useSale } from '../../hooks/useStoreSales'
import type { StoreSaleLine, StoreSaleReturnSummary } from '../../types/StoreSales.types'
import { STORE_PAYMENT_METHOD_LABEL, STORE_SALE_STATUS_VIEW, moneyText, paymentMethodText } from '../../utils/storeSalesUtils'
import { OrderSectionCard } from './OrderSectionCard'

export interface SaleReceiptModalProps {
  /** The sale to show; undefined keeps the dialog closed. */
  saleId: number | undefined
  pageTitle: string
  /** True for a member's own receipt (read through the shop endpoint). */
  mine?: boolean
  onPrint: (saleId: number) => void
  onClose: () => void
}

/**
 * The receipt of a sale on screen: the receipt number and date, the customer, the lines with what was already returned, the discount, the tax, the total, the payments and the change,
 * and the returns made against it. Print Receipt opens the print page. The figures are the ones saved when the sale was made.
 */
export function SaleReceiptModal({ saleId, pageTitle, mine = false, onPrint, onClose }: SaleReceiptModalProps) {
  //#region Hooks
  const staffSale = useSale(mine ? undefined : saleId)
  const myReceipt = useMyReceipt(mine ? saleId : undefined)
  const { data: sale, isLoading, error } = mine ? myReceipt : staffSale
  //#endregion

  //#region Columns
  const currency = sale?.header.currency ?? null
  const columns = useMemo<ColumnDef<StoreSaleLine>[]>(() => [
    { id: 'item', header: 'Item Name', accessorFn: (row) => (row.itemCode ? `${row.itemCode} - ${row.itemName}` : row.itemName), enableSorting: false },
    { id: 'quantity', header: 'Quantity', accessorKey: 'quantity', enableSorting: false },
    { id: 'price', header: 'Unit Price', accessorFn: (row) => moneyText(row.unitPrice, currency), enableSorting: false },
    { id: 'total', header: 'Line Total', accessorFn: (row) => moneyText(row.lineTotal, currency), enableSorting: false },
    { id: 'returned', header: 'Returned', accessorFn: (row) => row.returnedQuantity, enableSorting: false },
  ], [currency])

  const returnColumns = useMemo<ColumnDef<StoreSaleReturnSummary>[]>(() => [
    { id: 'returnNumber', header: 'Return Number', accessorKey: 'returnNumber', enableSorting: false },
    { id: 'returnDate', header: 'Return Date', accessorFn: (row) => formatDate(row.returnDate), enableSorting: false },
    { id: 'refund', header: 'Refund', accessorFn: (row) => moneyText(row.refundAmount, currency), enableSorting: false },
    { id: 'method', header: 'Refunded By', accessorFn: (row) => STORE_PAYMENT_METHOD_LABEL[row.refundMethod] ?? 'Other', enableSorting: false },
  ], [currency])
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgSaleReceipt"
      open={saleId !== undefined}
      onClose={onClose}
      size="xl"
      title="Receipt"
      description={sale ? `${sale.header.receiptNumber} On ${formatDate(sale.header.saleDate)}` : undefined}
      footer={(
        <Row gap={2} justify="end">
          <Button id="btnPrintSaleReceipt" variant="primary" startIcon={<Icon as={Printer} />} disabled={!sale} onClick={() => { if (saleId !== undefined) onPrint(saleId) }}>Print Receipt</Button>
          <Button id="btnCloseSaleReceipt" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>
        </Row>
      )}
    >
      <Show when={isLoading}><PageSpinner /></Show>
      <Show when={error}><Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert></Show>
      <Show when={sale}>
        {sale ? (
          <Stack gap={4}>
            <Row gap={3} wrap>
              <Badge tone={STORE_SALE_STATUS_VIEW[sale.header.status]?.tone ?? 'neutral'}>{STORE_SALE_STATUS_VIEW[sale.header.status]?.label ?? '-'}</Badge>
              <Text id="txtReceiptCustomer">{`Customer: ${sale.header.memberName ?? sale.header.customerName ?? 'Walk-In Customer'}`}</Text>
              <Text id="txtReceiptRecordedBy" tone="muted">{`Recorded By ${sale.header.createdByName ?? '-'}`}</Text>
            </Row>
            <OrderSectionCard id="cardReceiptItems" icon={ClipboardList} title="Items Sold">
              <DataTable id="tblReceiptLines" level="secondary" columns={columns} data={sale.lines} getRowId={(row) => String(row.lineId)} searchable={false} hidePrint initialPageSize={100} emptyTitle="No Items" emptyDescription="This sale has no items." />
            </OrderSectionCard>
            <FigureBand
              id="secSaleReceiptModalFigures"
              items={[
                { id: 'crdSaleReceiptTotalQuantity', label: 'Total Quantity', value: String(sale.lines.reduce((sum, line) => sum + line.quantity, 0)), icon: <Icon as={ClipboardList} />, tone: 'info' },
                { id: 'crdSaleReceiptSubtotal', label: 'Subtotal', value: moneyText(sale.header.subtotal, currency), icon: <Icon as={Layers} />, tone: 'info' },
                { id: 'crdSaleReceiptTotal', label: 'Total', value: moneyText(sale.header.total, currency), icon: <Icon as={Tag} />, tone: 'primary' },
              ]}
            />
            <OrderSectionCard id="cardReceiptPayments" icon={Wallet} title="Payments">
              <FigureBand
                id="secSaleReceiptModalFigures1"
                items={[
                  { id: 'crdSaleReceiptPaymentMethod', label: 'Payment Method', value: paymentMethodText(sale.payments), icon: <Icon as={Wallet} /> },
                  { id: 'crdSaleReceiptCashTendered', label: 'Cash Tendered', value: moneyText(sale.header.amountPaid, currency), icon: <Icon as={Layers} />, tone: 'info' },
                  { id: 'crdSaleReceiptAmountApplied', label: 'Amount Applied', value: moneyText(sale.header.total, currency), icon: <Icon as={Tag} />, tone: 'primary' },
                  { id: 'crdSaleReceiptChangeDue', label: 'Change Due', value: moneyText(sale.header.changeDue, currency), icon: <Icon as={Tag} />, tone: 'info' },
                ]}
              />
            </OrderSectionCard>
            <Show when={sale.returns.length > 0}>
              <OrderSectionCard id="cardReceiptReturns" icon={Undo2} title="Returns">
                <DataTable id="tblReceiptReturns" level="secondary" columns={returnColumns} data={sale.returns} getRowId={(row) => String(row.returnId)} searchable={false} hidePrint initialPageSize={100} emptyTitle="No Returns" emptyDescription="No return was made against this sale." />
              </OrderSectionCard>
            </Show>
            <Show when={sale.header.notes}>
              <Text id="txtReceiptNotes" tone="muted">{sale.header.notes}</Text>
            </Show>
          </Stack>
        ) : null}
      </Show>
    </Modal>
  )
  //#endregion
}
