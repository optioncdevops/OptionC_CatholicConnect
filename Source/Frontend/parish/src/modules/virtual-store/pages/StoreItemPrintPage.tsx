import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, PrintableTable, type PrintableTableColumn } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { toImageDataUrl } from '@app/utilities/imageData'
import { useStoreItemsPrint } from '../hooks/useVirtualStore'
import type { StoreItemRow } from '../types/VirtualStore.types'
import { STORE_AVAILABILITY_VIEW, STORE_PATHS, STORE_PUBLISH_VIEW, quantityText, storeLetterhead, storePrintedLine, storePrintStateFrom } from '../utils/virtualStoreUtils'

const PAGE_TITLE = 'Print Items'

/** The columns of the printed list. */
const PRINT_COLUMNS: readonly PrintableTableColumn<StoreItemRow>[] = [
  { key: 'name', header: 'Item Name', cell: (row) => row.name },
  { key: 'code', header: 'Item Code', cell: (row) => row.code },
  { key: 'category', header: 'Category', cell: (row) => row.categoryName },
  { key: 'quantity', header: 'Quantity Available', align: 'end', cell: (row) => quantityText(row.quantity, row.unitName) },
  { key: 'availability', header: 'Availability', cell: (row) => STORE_AVAILABILITY_VIEW[row.availabilityId]?.label },
  { key: 'publishStatus', header: 'Publish Status', cell: (row) => STORE_PUBLISH_VIEW[row.publishStatus]?.label },
  { key: 'updated', header: 'Last Updated', cell: (row) => formatDate(row.lastUpdated) },
]

/**
 * The print page of the Items list (`/store-item-print`, the list and its filters in `location.state`): the API answers every row (at most 2,000) with the parish
 * letterhead and the browser prints the sheet. More rows show the API's message; nothing is stored.
 */
export default function StoreItemPrintPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const printState = storePrintStateFrom(location.state)
  const print = useStoreItemsPrint(printState?.query)
  //#endregion

  //#region Render
  if (!printState) return <Navigate to={STORE_PATHS.list} replace />
  if (print.isLoading) return <PageSpinner />

  const back = <Button id="btnBackToStoreItems" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(printState.backTo) }}>Back</Button>
  if (print.error || !print.data)
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(print.error)}</Alert>
      </Stack>
    )

  const { header, title, filterLines, rows } = print.data
  return (
    <PrintableTable
      id="docStoreItems"
      printButtonId="btnPrintStoreItemsSheet"
      actions={back}
      title={title}
      letterhead={storeLetterhead(header)}
      logoSrc={toImageDataUrl(header.logo, header.logoContentType)}
      logoAlt={header.parishName}
      subtitle={filterLines}
      footer={storePrintedLine(print.data)}
      columns={PRINT_COLUMNS}
      rows={rows}
      getRowKey={(row) => String(row.id)}
    />
  )
  //#endregion
}
