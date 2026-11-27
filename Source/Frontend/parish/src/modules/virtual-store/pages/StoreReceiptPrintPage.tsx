import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, PrintableDocument } from '@app/components/ui'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { useMyReceipt } from '../hooks/useStoreOrders'
import { useSale } from '../hooks/useStoreSales'
import { STORE_PAYMENT_METHOD_LABEL, STORE_SALE_STATUS_VIEW, moneyText, storeReceiptPrintStateFrom } from '../utils/storeSalesUtils'
import { STORE_PATHS } from '../utils/virtualStoreUtils'

const PAGE_TITLE = 'Print Receipt'

/**
 * The print page of a receipt (`/store-receipt-print`, the sale and the page to go back to in `location.state`): the store's letterhead, the receipt number and date, the customer, the
 * items with their prices, the discount, the tax, the total, the payments and the change, and the store's footer. The figures are the ones saved when the sale was made; the browser
 * prints the sheet and nothing is stored.
 */
export default function StoreReceiptPrintPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const printState = storeReceiptPrintStateFrom(location.state)
  const own = printState?.mine === true
  const staffSale = useSale(own ? undefined : printState?.saleId)
  const myReceipt = useMyReceipt(own ? printState.saleId : undefined)
  const { data: sale, isLoading, error } = own ? myReceipt : staffSale
  //#endregion

  //#region Render
  if (!printState) return <Navigate to={STORE_PATHS.list} replace />
  if (isLoading) return <PageSpinner />

  const back = <Button id="btnBackToStoreSales" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(printState.backTo, { state: { tab: printState.backTab ?? (printState.mine ? 'receipts' : 'sales') } }) }}>Back</Button>
  if (error || !sale)
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Stack>
    )

  const currency = sale.header.currency
  return (
    <PrintableDocument
      id="docSaleReceipt"
      title="Receipt"
      letterhead={[sale.header.storeName, sale.header.location, sale.header.contactPhone]}
      printButtonId="btnPrintSaleReceiptSheet"
      actions={back}
      fields={[
        { id: 'txtPrintReceiptNumber', label: 'Receipt Number', value: sale.header.receiptNumber },
        { id: 'txtPrintReceiptDate', label: 'Date', value: formatDate(sale.header.saleDate) },
        { id: 'txtPrintReceiptCustomer', label: 'Customer', value: sale.header.memberName ?? sale.header.customerName ?? 'Walk-In Customer' },
        { id: 'txtPrintReceiptStatus', label: 'Status', value: STORE_SALE_STATUS_VIEW[sale.header.status]?.label },
        { id: 'txtPrintReceiptSubtotal', label: 'Subtotal', value: moneyText(sale.header.subtotal, currency) },
        { id: 'txtPrintReceiptDiscount', label: 'Discount', value: moneyText(sale.header.discountAmount, currency) },
        { id: 'txtPrintReceiptTax', label: `Tax (${String(sale.header.taxRate)} Percent)`, value: moneyText(sale.header.taxAmount, currency) },
        { id: 'txtPrintReceiptTotal', label: 'Total', value: moneyText(sale.header.total, currency) },
        { id: 'txtPrintReceiptPaid', label: 'Amount Paid', value: moneyText(sale.header.amountPaid, currency) },
        { id: 'txtPrintReceiptChange', label: 'Change Given', value: moneyText(sale.header.changeDue, currency) },
      ]}
      tables={[
        {
          id: 'tblPrintReceiptItems',
          title: 'Items',
          headers: ['Item Name', 'Quantity', 'Unit Price', 'Line Total'],
          rows: sale.lines.map((line) => [line.itemCode ? `${line.itemCode} - ${line.itemName}` : line.itemName, String(line.quantity), moneyText(line.unitPrice, currency), moneyText(line.lineTotal, currency)]),
        },
        {
          id: 'tblPrintReceiptPayments',
          title: 'Payments',
          headers: ['Payment Method', 'Amount', 'Reference'],
          rows: sale.payments.map((payment) => [STORE_PAYMENT_METHOD_LABEL[payment.method] ?? 'Other', moneyText(payment.amount, currency), payment.reference ?? '']),
        },
      ]}
      notes={sale.header.receiptFooter}
      issued={`Recorded On ${formatDateTime(sale.header.createdAt)}${sale.header.createdByName ? ` By ${sale.header.createdByName}` : ''}`}
    />
  )
  //#endregion
}
