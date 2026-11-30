import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, PrintableTable, type PrintableTableColumn } from '@app/components/ui'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { toImageDataUrl } from '@app/utilities/imageData'
import { useLowStockPrint, useStockBalancePrint, useStockMovementsPrint } from '../hooks/useVirtualStore'
import type { StoreInventoryPrint, StoreStockBalanceRow, StoreStockMovement } from '../types/VirtualStore.types'
import { STORE_MOVEMENT_TYPE_LABEL, storeInventoryPrintStateFrom } from '../utils/storeInventoryUtils'
import { STORE_AVAILABILITY_VIEW, STORE_PATHS, quantityText, storeLetterhead } from '../utils/virtualStoreUtils'

const PAGE_TITLE = 'Print Stock'

/** The columns of the printed stock balance and low stock list. */
const BALANCE_COLUMNS: readonly PrintableTableColumn<StoreStockBalanceRow>[] = [
  { key: 'name', header: 'Item Name', cell: (row) => row.name },
  { key: 'code', header: 'Item Code', cell: (row) => row.code },
  { key: 'category', header: 'Category', cell: (row) => row.categoryName },
  { key: 'quantity', header: 'Available Quantity', align: 'end', cell: (row) => quantityText(row.quantity, row.unitName) },
  { key: 'lowStockLevel', header: 'Low Stock Level', align: 'end', cell: (row) => row.lowStockLevel },
  { key: 'status', header: 'Status', cell: (row) => STORE_AVAILABILITY_VIEW[row.availabilityId]?.label },
  { key: 'updated', header: 'Last Updated', cell: (row) => formatDate(row.lastUpdated) },
]

/** The columns of the printed stock history. */
const MOVEMENT_COLUMNS: readonly PrintableTableColumn<StoreStockMovement>[] = [
  { key: 'date', header: 'Date', cell: (row) => formatDate(row.movementDate) },
  { key: 'item', header: 'Item Name', cell: (row) => row.itemName },
  { key: 'type', header: 'Type', cell: (row) => STORE_MOVEMENT_TYPE_LABEL[row.movementType] },
  { key: 'change', header: 'Change', align: 'end', cell: (row) => row.quantityChange },
  { key: 'before', header: 'Before', align: 'end', cell: (row) => row.quantityBefore },
  { key: 'after', header: 'After', align: 'end', cell: (row) => row.quantityAfter },
  { key: 'reference', header: 'Reference', cell: (row) => row.reference },
  { key: 'reason', header: 'Reason', cell: (row) => row.reason },
  { key: 'by', header: 'Recorded By', cell: (row) => row.recordedBy },
]

/** The line under a printed stock list: the time it was read (local time) and the caller. */
const printedLine = (print: StoreInventoryPrint<unknown>): string =>
  print.header.printedBy ? `Printed On ${formatDateTime(print.printedOn)} By ${print.header.printedBy}` : `Printed On ${formatDateTime(print.printedOn)}`

/**
 * The print page of the stock lists (`/store-inventory-print`, the list, its query and the page to go back to in `location.state`): the API answers every row (at most 2,000)
 * with the parish letterhead and the browser prints the sheet. More rows show the API's message; nothing is stored.
 */
export default function StoreInventoryPrintPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const printState = storeInventoryPrintStateFrom(location.state)
  const balance = useStockBalancePrint(printState?.kind === 'balance' ? printState.query : undefined)
  const lowStock = useLowStockPrint(printState?.kind === 'lowStock' ? printState.query : undefined)
  const movements = useStockMovementsPrint(printState?.kind === 'movements' ? printState.query : undefined)
  //#endregion

  //#region Render
  if (!printState) return <Navigate to={STORE_PATHS.list} replace />

  const active = printState.kind === 'balance' ? balance : printState.kind === 'lowStock' ? lowStock : movements
  if (active.isLoading) return <PageSpinner />

  const back = <Button id="btnBackToStoreInventory" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(printState.backTo, { state: { tab: 'inventory' } }) }}>Back</Button>
  if (active.error || !active.data)
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(active.error)}</Alert>
      </Stack>
    )

  const { header, title, filterLines } = active.data
  const common = { printButtonId: 'btnPrintStockSheet', actions: back, title, letterhead: storeLetterhead(header), logoSrc: toImageDataUrl(header.logo, header.logoContentType), logoAlt: header.parishName, subtitle: filterLines, footer: printedLine(active.data) }
  if (printState.kind === 'movements' && movements.data)
    return <PrintableTable id="docStockMovements" {...common} columns={MOVEMENT_COLUMNS} rows={movements.data.rows} getRowKey={(row) => String(row.id)} />

  const rows = (printState.kind === 'balance' ? balance.data?.rows : lowStock.data?.rows) ?? []
  return <PrintableTable id={printState.kind === 'balance' ? 'docStockBalance' : 'docLowStock'} {...common} columns={BALANCE_COLUMNS} rows={rows} getRowKey={(row) => String(row.id)} />
  //#endregion
}
