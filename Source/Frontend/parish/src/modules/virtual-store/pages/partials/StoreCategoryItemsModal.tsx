import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show } from '@app/components/layout'
import { Alert, Button, Modal } from '@app/components/ui'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import { useStoreItems } from '../../hooks/useVirtualStore'
import type { StoreCategory, StoreItemRow } from '../../types/VirtualStore.types'
import { priceText, quantityText } from '../../utils/virtualStoreUtils'
import { StoreAvailabilityBadge, StorePublishBadge } from './StoreStatusBadges'

export interface StoreCategoryItemsModalProps {
  /** The category whose items are listed; null keeps the dialog closed. */
  category: StoreCategory | null
  pageTitle: string
  onClose: () => void
}

/** The items of one category (opened from its Item Count): the same server-bound list as the Items tab, filtered to the category, read only. */
export function StoreCategoryItemsModal({ category, pageTitle, onClose }: StoreCategoryItemsModalProps) {
  return <Show when={category}>{category ? <CategoryItemsBody key={category.id} category={category} pageTitle={pageTitle} onClose={onClose} /> : null}</Show>
}

/** The open dialog; keyed by the category so another category starts on page one. */
function CategoryItemsBody({ category, pageTitle, onClose }: { category: StoreCategory; pageTitle: string; onClose: () => void }) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useStoreItems({
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: emptyToUndefined(state.search),
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
    categoryId: category.id,
  })
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreItemRow>[]>(() => [
    { id: 'name', header: 'Item Name', accessorKey: 'name' },
    { id: 'code', header: 'Item Code', accessorFn: (row) => row.code ?? '-' },
    { id: 'quantity', header: 'Quantity Available', accessorFn: (row) => quantityText(row.quantity, row.unitName) },
    { id: 'price', header: 'Price', enableSorting: false, accessorFn: (row) => (row.price === null ? 'No Price' : priceText(row.price, null)) },
    { id: 'status', header: 'Availability', accessorFn: (row) => row.availabilityId, cell: ({ row }) => <StoreAvailabilityBadge availabilityId={row.original.availabilityId} /> },
    { id: 'publishStatus', header: 'Status', accessorFn: (row) => row.publishStatus, cell: ({ row }) => <StorePublishBadge publishStatus={row.original.publishStatus} />, enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal id="dlgStoreCategoryItems" open onClose={onClose} title={`${category.name} Items`} size="2xl" footer={<Button id="btnCloseStoreCategoryItems" variant="outline" onClick={onClose}>Close</Button>}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        level="secondary"
        id="tblStoreCategoryItems"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        hidePrint
        emptyTitle="No Items Found"
        emptyDescription="This category has no items yet."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Modal>
  )
  //#endregion
}
