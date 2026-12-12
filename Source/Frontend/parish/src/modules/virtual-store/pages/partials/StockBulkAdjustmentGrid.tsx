import { useCallback, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { InputField, Select } from '@app/components/formControls'
import { FilterBar, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { digitsOnly } from '@app/utilities/inputFormat'
import { useAdjustStockBulk, useStockBalance, useStoreItemOptions } from '../../hooks/useVirtualStore'
import type { StoreBulkAdjustmentGridRow } from '../../types/VirtualStore.types'
import { STORE_ADJUSTMENT_PAGE_SIZE, adjustmentDifference, adjustmentDifferenceText, adjustmentGridValues, newSubmissionKey, toBulkAdjustmentInput, toStockBalanceQuery } from '../../utils/storeInventoryUtils'
import { lookupOptions } from '../../utils/virtualStoreUtils'
import { STORE_FIELD_LIMITS, STORE_MESSAGES, storeBulkAdjustmentSchema } from '../../validators/VirtualStore.validator'

/** The errors of the grid without the one of the row at `position`. */
const omitKey = (errors: Record<number, string>, position: number): Record<number, string> => {
  if (!(position in errors)) return errors
  return Object.fromEntries(Object.entries(errors).filter(([key]) => key !== String(position)))
}

/** True when the Adjusted Stock is entered and differs from the Current Stock: only then the Reason is entered. */
const isAdjusted = (adjusted: string, current: number): boolean => {
  const difference = adjustmentDifference(adjusted, current)
  return difference !== undefined && difference !== 0
}

export interface StockBulkAdjustmentGridProps {
  pageTitle: string
  /** The search text the grid opens with (the name of the item chosen on another tab). */
  initialSearch: string
}

/**
 * The Stock Adjustment grid: the items that are not archived in the shared table, 50 to a page (search by name or code, filter by category, sort, all bound on the server). Each row
 * shows the Current Stock, a field for the Adjusted Stock, the Difference (worked out as it is typed: +5, -2, 0) and a field for its own Reason. Only the rows whose adjusted stock differs
 * from the current stock are posted (each needs a reason), together in one operation with one submission key, so a double press cannot post them twice; the API keeps every adjustment
 * with its reason, date and user in the stock history. A change of page, search, sort or filter drops the entries not yet saved; Cancel starts again.
 */
export function StockBulkAdjustmentGrid({ pageTitle, initialSearch }: StockBulkAdjustmentGridProps) {
  //#region Hooks
  const options = useStoreItemOptions()
  const adjustBulk = useAdjustStockBulk()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>({ ...INITIAL_TABLE_STATE, pageSize: STORE_ADJUSTMENT_PAGE_SIZE, search: initialSearch })
  const [categoryId, setCategoryId] = useState('')
  const [counts, setCounts] = useState<Record<number, string>>({})
  const [reasons, setReasons] = useState<Record<number, string>>({})
  const [errors, setErrors] = useState<Record<number, string>>({})
  const [reasonErrors, setReasonErrors] = useState<Record<number, string>>({})
  const [formError, setFormError] = useState<string>()
  const [submissionKey, setSubmissionKey] = useState(newSubmissionKey)
  const { data, isLoading, isFetching, error } = useStockBalance(toStockBalanceQuery({ categoryId, availabilityId: '' }, state))
  const items = useMemo(() => data?.items ?? [], [data])
  //#endregion

  //#region Handlers
  const dropEntries = () => {
    setCounts({})
    setReasons({})
    setErrors({})
    setReasonErrors({})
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

  /** Keeps only digits in the Adjusted Stock and removes the errors of that row as soon as it is edited. */
  const changeCount = useCallback((itemId: number, counted: string) => {
    setCounts((current) => ({ ...current, [itemId]: digitsOnly(counted) }))
    const position = items.findIndex((row) => row.id === itemId)
    setErrors((current) => omitKey(current, position))
    setReasonErrors((current) => omitKey(current, position))
  }, [items])

  const changeReason = useCallback((itemId: number, text: string) => {
    setReasons((current) => ({ ...current, [itemId]: text }))
    const position = items.findIndex((row) => row.id === itemId)
    setReasonErrors((current) => omitKey(current, position))
  }, [items])

  const cancel = () => { dropEntries() }

  const save = async () => {
    if (adjustBulk.isPending) return
    setFormError(undefined)
    const base = adjustmentGridValues(items)
    const values = { rows: base.rows.map((row) => ({ ...row, counted: counts[row.itemId] ?? '', reason: reasons[row.itemId] ?? '' })) }
    const parsed = storeBulkAdjustmentSchema.safeParse(values)
    if (!parsed.success) {
      const rowErrors: Record<number, string> = {}
      const rowReasonErrors: Record<number, string> = {}
      for (const issue of parsed.error.issues) {
        const [section, position, field] = issue.path
        if (section !== 'rows' || typeof position !== 'number') continue
        if (field === 'reason') rowReasonErrors[position] ??= issue.message
        else rowErrors[position] ??= issue.message
      }
      setErrors(rowErrors)
      setReasonErrors(rowReasonErrors)
      return
    }
    setErrors({})
    setReasonErrors({})
    const input = toBulkAdjustmentInput(values, submissionKey)
    if (input.rows.length === 0) {
      setFormError(STORE_MESSAGES.adjustmentNothingChanged)
      return
    }
    try {
      notify.result(pageTitle, await adjustBulk.mutateAsync(input))
      setSubmissionKey(newSubmissionKey())
      dropEntries()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }
  //#endregion

  //#region Columns
  const gridRows = useMemo<StoreBulkAdjustmentGridRow[]>(() => items.map((row, index) => ({ itemId: row.id, code: row.code, name: row.name, categoryName: row.categoryName, current: row.quantity, counted: counts[row.id] ?? '', reason: reasons[row.id] ?? '', error: errors[index], reasonError: reasonErrors[index] })), [items, counts, reasons, errors, reasonErrors])

  const columns = useMemo<ColumnDef<StoreBulkAdjustmentGridRow>[]>(() => [
    { id: 'name', header: 'Item Name', accessorKey: 'name' },
    { id: 'quantity', header: 'Current Stock', accessorKey: 'current' },
    {
      id: 'counted',
      header: 'Adjusted Stock',
      enableSorting: false,
      cell: ({ row }) => (
        <InputField
          id={`txtBulkCounted${String(row.original.itemId)}`}
          label={`${row.original.name} Adjusted Stock`}
          hideLabel
          placeholder="Enter adjusted stock"
          value={row.original.counted}
          error={row.original.error}
          inputMode="numeric"
          maxLength={STORE_FIELD_LIMITS.quantityDigits}
          autoComplete="off"
          onChange={(e) => { changeCount(row.original.itemId, e.target.value) }}
        />
      ),
    },
    {
      id: 'difference',
      header: 'Difference',
      enableSorting: false,
      accessorFn: (row) => adjustmentDifferenceText(row.counted, row.current),
      cell: ({ row }) => {
        const difference = adjustmentDifference(row.original.counted, row.original.current)
        const tone = difference === undefined || difference === 0 ? 'neutral' : difference > 0 ? 'success' : 'danger'
        return <Badge tone={tone}>{adjustmentDifferenceText(row.original.counted, row.original.current)}</Badge>
      },
    },
    {
      id: 'reason',
      header: 'Reason',
      enableSorting: false,
      cell: ({ row }) => (
        <InputField
          id={`txtBulkReason${String(row.original.itemId)}`}
          label={`${row.original.name} Reason`}
          hideLabel
          placeholder="Enter reason"
          value={row.original.reason}
          error={row.original.reasonError}
          disabled={!isAdjusted(row.original.counted, row.original.current)}
          maxLength={STORE_FIELD_LIMITS.stockReason}
          autoComplete="off"
          onChange={(e) => { changeReason(row.original.itemId, e.target.value) }}
        />
      ),
    },
  ], [changeCount, changeReason])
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
      <Text id="txtBulkAdjustmentHint" tone="muted">{`${String(data?.totalCount ?? 0)} Items. Enter the adjusted stock and the reason of each item you are correcting, then save them together.`}</Text>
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
        footer={(
          <Row gap={3} justify="center">
            <Button startIcon={<Icon as={Save} />} id="btnSaveBulkAdjustment" variant="primary" loading={adjustBulk.isPending} disabled={items.length === 0} onClick={() => { void save() }}>Save</Button>
            <Button startIcon={<Icon as={X} />} id="btnCancelBulkAdjustment" variant="outline" onClick={cancel} disabled={adjustBulk.isPending}>Cancel</Button>
          </Row>
        )}
      />
    </Stack>
  )
  //#endregion
}
