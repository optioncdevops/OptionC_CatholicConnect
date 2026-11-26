import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Show } from '@app/components/layout'
import { Alert, PrimaryCard } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useStoreItemHistory } from '../../hooks/useVirtualStore'
import type { StoreItemHistory } from '../../types/VirtualStore.types'

export interface StoreItemHistoryCardProps {
  itemId: number
  pageTitle: string
}

/** The History panel of the item form: the last 20 changes (the field, the old and the new value, the reason, who and when), newest first, from the API. */
export function StoreItemHistoryCard({ itemId, pageTitle }: StoreItemHistoryCardProps) {
  //#region Hooks
  const history = useStoreItemHistory(itemId)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreItemHistory>[]>(() => [
    { id: 'changedAt', header: 'Changed On', accessorFn: (row) => formatUtcDateTime(row.changedAt), enableSorting: false },
    { id: 'field', header: 'Field', accessorKey: 'field', enableSorting: false },
    { id: 'oldValue', header: 'Old Value', accessorFn: (row) => row.oldValue ?? '-', enableSorting: false },
    { id: 'newValue', header: 'New Value', accessorFn: (row) => row.newValue ?? '-', enableSorting: false },
    { id: 'reason', header: 'Reason', accessorFn: (row) => row.reason ?? '-', enableSorting: false },
    { id: 'changedBy', header: 'Changed By', accessorFn: (row) => row.changedByName ?? '-', enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="cardStoreItemHistory" title="History" description="The last 20 changes of this item.">
      <Show when={history.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(history.error)}</Alert>
      </Show>
      <DataTable
        level="secondary"
        id="tblStoreItemHistory"
        columns={columns}
        data={history.data ?? []}
        getRowId={(row) => `${row.changedAt}-${row.field}`}
        loading={history.isLoading}
        searchable={false}
        columnMenu={false}
        hidePrint
        emptyTitle="No Changes Yet"
        emptyDescription="Changes to the quantity and the publish status are recorded here."
      />
    </PrimaryCard>
  )
  //#endregion
}
