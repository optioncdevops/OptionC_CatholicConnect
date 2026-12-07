import { useMemo, useState } from 'react'
import { FileSpreadsheet, Filter, Printer, Undo2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { InputField, Select } from '@app/components/formControls'
import { FilterAction, FilterBar, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, type BadgeTone } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { saveFile } from '@app/utilities/fileDownload'
import { useStockMovements, useStockMovementsExport, useStoreItemOptions } from '../../hooks/useVirtualStore'
import type { StoreStockMovement } from '../../types/VirtualStore.types'
import {
  STORE_INVENTORY_EXPORT_FILE, STORE_INVENTORY_PATHS, STORE_MOVEMENT_TYPE_LABEL, STORE_MOVEMENT_TYPE_OPTIONS, STORE_SOURCE_LABEL, STORE_STOCK_OUT_REASON_LABEL, emptyStoreMovementFilters, toStockMovementQuery,
} from '../../utils/storeInventoryUtils'
import { lookupOptions } from '../../utils/virtualStoreUtils'
import { STORE_MOVEMENT_TYPE } from '../../validators/VirtualStore.validator'
import { StockReverseModal } from './StockReverseModal'

export interface StockHistoryTabProps {
  pageTitle: string
  canWrite: boolean
}

/** The tone of the badge of each movement type. */
const MOVEMENT_TONE: Record<number, BadgeTone> = {
  [STORE_MOVEMENT_TYPE.opening]: 'info',
  [STORE_MOVEMENT_TYPE.stockIn]: 'success',
  [STORE_MOVEMENT_TYPE.stockOut]: 'warning',
  [STORE_MOVEMENT_TYPE.adjustment]: 'primary',
  [STORE_MOVEMENT_TYPE.reversal]: 'neutral',
}

/**
 * The Stock History tab: every movement of the ledger, newest first (search by item, code or reference; filters Category, Movement Type and a day range; sorted by date, item,
 * type or quantity), bound on the server, with Print and Export To Excel. A posted movement is never deleted or edited: a row that can still be undone has a Reverse action,
 * which posts a linked correction with a reason.
 */
export function StockHistoryTab({ pageTitle, canWrite }: StockHistoryTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const options = useStoreItemOptions()
  const exportMovements = useStockMovementsExport()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState(emptyStoreMovementFilters)
  const [toReverse, setToReverse] = useState<StoreStockMovement | null>(null)
  const query = toStockMovementQuery(filters, state)
  const { data, isLoading, isFetching, error } = useStockMovements(query)
  const hasFilter = filters.categoryId !== '' || filters.movementType !== '' || filters.dateFrom !== '' || filters.dateTo !== ''
  //#endregion

  //#region Handlers
  const changeFilters = (patch: Partial<typeof filters>) => {
    setFilters((current) => ({ ...current, ...patch }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const print = () => { void navigate(STORE_INVENTORY_PATHS.print, { state: { kind: 'movements', query, backTo: '/virtual-store' } }) }

  const download = () => {
    exportMovements.mutate(query, { onSuccess: (file) => { saveFile(file, STORE_INVENTORY_EXPORT_FILE.movements) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreStockMovement>[]>(() => [
    { id: 'date', header: 'Date', accessorFn: (row) => formatDate(row.movementDate) },
    { id: 'item', header: 'Item Name', accessorFn: (row) => (row.itemCode ? `${row.itemCode} - ${row.itemName}` : row.itemName) },
    { id: 'type', header: 'Type', accessorFn: (row) => row.movementType, cell: ({ row }) => <Badge tone={MOVEMENT_TONE[row.original.movementType] ?? 'neutral'}>{STORE_MOVEMENT_TYPE_LABEL[row.original.movementType] ?? '-'}</Badge> },
    { id: 'quantity', header: 'Change', accessorFn: (row) => (row.quantityChange > 0 ? `+${String(row.quantityChange)}` : String(row.quantityChange)) },
    { id: 'before', header: 'Before', accessorFn: (row) => row.quantityBefore, enableSorting: false },
    { id: 'after', header: 'After', accessorFn: (row) => row.quantityAfter, enableSorting: false },
    {
      id: 'detail',
      header: 'Source Or Reason',
      enableSorting: false,
      accessorFn: (row) => row.reason ?? STORE_STOCK_OUT_REASON_LABEL[row.reasonCode ?? 0] ?? STORE_SOURCE_LABEL[row.sourceType ?? 0] ?? '-',
    },
    { id: 'reference', header: 'Reference', accessorFn: (row) => row.reference ?? '-', enableSorting: false },
    { id: 'recordedBy', header: 'Recorded By', accessorFn: (row) => row.recordedBy ?? '-', enableSorting: false },
    {
      id: 'state',
      header: 'Status',
      enableSorting: false,
      accessorFn: (row) => (row.isReversed ? 'Reversed' : ''),
      cell: ({ row }) => (row.original.isReversed ? <Badge tone="neutral">Reversed</Badge> : <Text tone="subtle">-</Text>),
    },
    actionsColumn<StoreStockMovement>((row) => (canWrite && row.canReverse
      ? [{ key: 'reverse', id: 'menuItemReverseMovement', label: 'Reverse', icon: <Icon as={Undo2} />, onSelect: () => { setToReverse(row) } }]
      : []), (row) => row.itemName),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <Text id="txtStockHistoryNote" tone="muted">Posted movements are never deleted or edited. To correct one, reverse it: the reversal is a new movement linked to the first.</Text>
      <FilterBar fit tight>
        <Select id="filterStockHistoryCategory" label="Category" placeholder="All Categories" value={filters.categoryId} onChange={(value) => { changeFilters({ categoryId: value ?? '' }) }} options={lookupOptions(options.data?.categories ?? [])} />
        <Select id="filterStockHistoryType" label="Movement Type" placeholder="All Movement Types" value={filters.movementType} onChange={(value) => { changeFilters({ movementType: value ?? '' }) }} options={STORE_MOVEMENT_TYPE_OPTIONS} />
        <InputField id="dtpStockHistoryFrom" label="From" type="date" placeholder="Select start date" value={filters.dateFrom} onChange={(e) => { changeFilters({ dateFrom: e.target.value }) }} />
        <InputField id="dtpStockHistoryTo" label="To" type="date" placeholder="Select end date" value={filters.dateTo} onChange={(e) => { changeFilters({ dateTo: e.target.value }) }} />
        <FilterAction>
          <Button id="btnClearStockHistoryFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={!hasFilter} onClick={() => { setFilters(emptyStoreMovementFilters()); setState((current) => ({ ...current, pageIndex: 0 })) }}>Clear Filters</Button>
        </FilterAction>
      </FilterBar>
      <DataTable
        id="tblStockHistory"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        emptyTitle="No Movements Found"
        emptyDescription="Try a different search or filter, or record the first stock movement."
        toolbarActions={(
          <Row gap={2} wrap>
            <Button id="btnPrintStockHistory" size="sm" variant="outline" startIcon={<Icon as={Printer} />} disabled={!data || data.totalCount === 0} onClick={print}>Print</Button>
            <Button id="btnExportStockHistory" size="sm" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} disabled={!data || data.totalCount === 0} loading={exportMovements.isPending} onClick={download}>Export To Excel</Button>
          </Row>
        )}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <StockReverseModal movement={toReverse} pageTitle={pageTitle} onClose={() => { setToReverse(null) }} />
    </Stack>
  )
  //#endregion
}
