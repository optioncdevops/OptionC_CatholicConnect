import { useCallback, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { InputField, Select } from '@app/components/formControls'
import { FilterBar, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, PrimaryCard } from '@app/components/ui'
import { useAdjustStockBulk, useStockBalance, useStoreItemOptions } from '../../hooks/useVirtualStore'
import type { StoreBulkAdjustmentGridRow } from '../../types/VirtualStore.types'
import { STORE_ADJUSTMENT_PAGE_SIZE, adjustmentGridValues, newSubmissionKey, toBulkAdjustmentInput, toStockBalanceQuery } from '../../utils/storeInventoryUtils'
import { lookupOptions } from '../../utils/virtualStoreUtils'
import { STORE_FIELD_LIMITS, storeBulkAdjustmentSchema } from '../../validators/VirtualStore.validator'

export interface StockBulkAdjustmentGridProps {
  pageTitle: string
}

/**
 * The bulk adjustment of the Adjustments tab: the items that are not archived in the shared table, 50 to a page (search by name or code, filter by category, sort, all bound on the
 * server), each with a field for the counted quantity, saved together with one reason. Only the rows that were filled in and differ from the quantity on record are posted, one adjustment
 * each. A change of page, search, sort or filter drops the counts not yet saved; Cancel starts again.
 */
export function StockBulkAdjustmentGrid({ pageTitle }: StockBulkAdjustmentGridProps) {
  //#region Hooks
  const options = useStoreItemOptions()
  const adjustBulk = useAdjustStockBulk()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>({ ...INITIAL_TABLE_STATE, pageSize: STORE_ADJUSTMENT_PAGE_SIZE })
  const [categoryId, setCategoryId] = useState('')
  const [counts, setCounts] = useState<Record<number, string>>({})
  const [reason, setReason] = useState('')
  const [errors, setErrors] = useState<Record<number, string>>({})
  const [reasonError, setReasonError] = useState<string>()
  const [formError, setFormError] = useState<string>()
  const [submissionKey, setSubmissionKey] = useState(newSubmissionKey)
  const { data, isLoading, isFetching, error } = useStockBalance(toStockBalanceQuery({ categoryId, availabilityId: '' }, state))
  const items = useMemo(() => data?.items ?? [], [data])
  //#endregion

  //#region Handlers
  const dropEntries = () => {
    setCounts({})
    setErrors({})
    setReasonError(undefined)
    setFormError(undefined)
  }

  const changeTable = (next: TableState) => {
    setState(next)
    dropEntries()
  }

  const changeCategory = (value: string | null) => {
    setCategoryId(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
    dropEntries()
  }

  const changeCount = useCallback((itemId: number, counted: string) => {
    setCounts((current) => ({ ...current, [itemId]: counted }))
  }, [])

  const cancel = () => {
    dropEntries()
    setReason('')
  }

  const save = async () => {
    setFormError(undefined)
    const base = adjustmentGridValues(items)
    const values = { rows: base.rows.map((row) => ({ ...row, counted: counts[row.itemId] ?? '' })), reason }
    const parsed = storeBulkAdjustmentSchema.safeParse(values)
    if (!parsed.success) {
      const rowErrors: Record<number, string> = {}
      let reasonIssue: string | undefined
      for (const issue of parsed.error.issues) {
        const [section, position] = issue.path
        if (section === 'rows' && typeof position === 'number') rowErrors[position] ??= issue.message
        else if (section === 'reason') reasonIssue ??= issue.message
      }
      setErrors(rowErrors)
      setReasonError(reasonIssue)
      return
    }
    setErrors({})
    setReasonError(undefined)
    try {
      notify.result(pageTitle, await adjustBulk.mutateAsync(toBulkAdjustmentInput(values, submissionKey)))
      setSubmissionKey(newSubmissionKey())
      dropEntries()
      setReason('')
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }
  //#endregion

  //#region Columns
  const gridRows = useMemo<StoreBulkAdjustmentGridRow[]>(() => items.map((row, index) => ({ itemId: row.id, code: row.code, name: row.name, categoryName: row.categoryName, current: row.quantity, counted: counts[row.id] ?? '', error: errors[index] })), [items, counts, errors])

  const columns = useMemo<ColumnDef<StoreBulkAdjustmentGridRow>[]>(() => [
    { id: 'code', header: 'Item Code', accessorFn: (row) => row.code ?? '-' },
    { id: 'name', header: 'Item Name', accessorKey: 'name' },
    { id: 'category', header: 'Category', accessorKey: 'categoryName' },
    { id: 'quantity', header: 'On Record', accessorKey: 'current' },
    {
      id: 'counted',
      header: 'Counted Quantity',
      enableSorting: false,
      cell: ({ row }) => (
        <InputField
          id={`txtBulkCounted${String(row.original.itemId)}`}
          label={`${row.original.name} Counted Quantity`}
          hideLabel
          placeholder="Enter counted quantity"
          value={row.original.counted}
          error={row.original.error}
          inputMode="numeric"
          autoComplete="off"
          onChange={(e) => { changeCount(row.original.itemId, e.target.value) }}
        />
      ),
    },
  ], [changeCount])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <Show when={formError}>
        <Alert tone="danger" title={pageTitle}>{formError}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterBulkAdjustmentCategory" label="Category" placeholder="All" value={categoryId} onChange={changeCategory} options={lookupOptions(options.data?.categories ?? [])} />
      </FilterBar>
      <Text id="txtBulkAdjustmentHint" tone="muted">{`${String(data?.totalCount ?? 0)} Items. Enter the counted quantity of the items you counted and save them together.`}</Text>
      <DataTable
        id="tblBulkAdjustment"
        columns={columns}
        data={gridRows}
        getRowId={(row) => String(row.itemId)}
        loading={isLoading || isFetching}
        hidePrint
        emptyTitle="No Items Found"
        emptyDescription="Try a different search or filter, or add the first item."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: changeTable }}
      />
      <PrimaryCard id="cardBulkAdjustmentSave" title="Save The Counts" description="One reason is saved with every adjustment of the batch.">
        <Stack gap={4}>
          <InputField id="txtBulkReason" label="Reason" required placeholder="Enter reason, for example Quarterly Count" value={reason} error={reasonError} maxLength={STORE_FIELD_LIMITS.stockReason} autoComplete="off" onChange={(e) => { setReason(e.target.value) }} />
          <Text size="xs" tone="muted">Leave a count empty to skip the item. Each item that changes gets its own adjustment, with the same reason.</Text>
          <Row gap={3} justify="center">
            <Button startIcon={<Icon as={Save} />} id="btnSaveBulkAdjustment" variant="primary" loading={adjustBulk.isPending} disabled={items.length === 0} onClick={() => { void save() }}>Save</Button>
            <Button startIcon={<Icon as={X} />} id="btnCancelBulkAdjustment" variant="outline" onClick={cancel} disabled={adjustBulk.isPending}>Cancel</Button>
          </Row>
        </Stack>
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
