import { useState } from 'react'
import { ChevronLeft, ChevronRight, Filter, Save, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { InputField, Select } from '@app/components/formControls'
import { FilterAction, FilterBar, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import { useAdjustStockBulk, useStockBalance, useStoreItemOptions } from '../../hooks/useVirtualStore'
import type { StoreBulkAdjustmentFormValues, StoreStockBalanceRow } from '../../types/VirtualStore.types'
import { STORE_ADJUSTMENT_PAGE_SIZE, adjustmentGridValues, newSubmissionKey, toBulkAdjustmentInput } from '../../utils/storeInventoryUtils'
import { lookupOptions } from '../../utils/virtualStoreUtils'
import { STORE_FIELD_LIMITS, storeBulkAdjustmentSchema } from '../../validators/VirtualStore.validator'

export interface StockBulkAdjustmentGridProps {
  pageTitle: string
}

interface BulkGridFormProps {
  rows: StoreStockBalanceRow[]
  pageTitle: string
  /** Called after a successful save and on Cancel: the grid starts again from the saved quantities. */
  onDone: () => void
}

/** The grid: the counted quantity of each listed item and one reason for the batch. Only the rows that were filled in and differ from the quantity on record are posted, one adjustment each. */
function BulkGridForm({ rows, pageTitle, onDone }: BulkGridFormProps) {
  //#region Hooks
  const adjustBulk = useAdjustStockBulk()
  //#endregion

  //#region States
  const [values, setValues] = useState<StoreBulkAdjustmentFormValues>(() => adjustmentGridValues(rows))
  const [errors, setErrors] = useState<Record<number, string>>({})
  const [reasonError, setReasonError] = useState<string>()
  const [formError, setFormError] = useState<string>()
  const [submissionKey, setSubmissionKey] = useState(newSubmissionKey)
  //#endregion

  //#region Handlers
  const changeCount = (index: number, counted: string) => {
    setValues((current) => ({ ...current, rows: current.rows.map((row, position) => (position === index ? { ...row, counted } : row)) }))
  }

  const save = async () => {
    setFormError(undefined)
    const parsed = storeBulkAdjustmentSchema.safeParse(values)
    if (!parsed.success) {
      const rowErrors: Record<number, string> = {}
      let reason: string | undefined
      for (const issue of parsed.error.issues) {
        const [section, position] = issue.path
        if (section === 'rows' && typeof position === 'number') rowErrors[position] ??= issue.message
        else if (section === 'reason') reason ??= issue.message
      }
      setErrors(rowErrors)
      setReasonError(reason)
      return
    }
    setErrors({})
    setReasonError(undefined)
    try {
      notify.result(pageTitle, await adjustBulk.mutateAsync(toBulkAdjustmentInput(values, submissionKey)))
      setSubmissionKey(newSubmissionKey())
      onDone()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={formError}>
        <Alert tone="danger" title={pageTitle}>{formError}</Alert>
      </Show>
      {values.rows.map((row, index) => (
        <InputField
          key={row.itemId}
          id={`txtBulkCounted${String(row.itemId)}`}
          label={`${row.name} (On Record: ${String(row.current)})`}
          placeholder="Enter counted quantity"
          value={row.counted}
          error={errors[index]}
          inputMode="numeric"
          autoComplete="off"
          onChange={(e) => { changeCount(index, e.target.value) }}
        />
      ))}
      <InputField id="txtBulkReason" label="Reason" required placeholder="Enter reason, for example Quarterly Count" value={values.reason} error={reasonError} maxLength={STORE_FIELD_LIMITS.stockReason} autoComplete="off" onChange={(e) => { setValues((current) => ({ ...current, reason: e.target.value })) }} />
      <Text size="xs" tone="muted">Leave a count empty to skip the item. Each item that changes gets its own adjustment, with the same reason.</Text>
      <Row gap={3} justify="center">
        <Button startIcon={<Icon as={Save} />} id="btnSaveBulkAdjustment" variant="primary" loading={adjustBulk.isPending} onClick={() => { void save() }}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelBulkAdjustment" variant="outline" onClick={onDone} disabled={adjustBulk.isPending}>Cancel</Button>
      </Row>
    </Stack>
  )
  //#endregion
}

/**
 * The bulk adjustment of the Adjustments tab: the items that are not archived, 50 to a page (search by name or code, filter by category, bound on the server), each with a
 * field for the counted quantity, saved together with one reason. A change of page or filter drops the counts not yet saved; Cancel starts again.
 */
export function StockBulkAdjustmentGrid({ pageTitle }: StockBulkAdjustmentGridProps) {
  //#region Hooks
  const options = useStoreItemOptions()
  //#endregion

  //#region States
  const [searchText, setSearchText] = useState('')
  const [categoryId, setCategoryId] = useState('')
  const [pageIndex, setPageIndex] = useState(0)
  const [resetCount, setResetCount] = useState(0)
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  const { data, isLoading, isFetching, error } = useStockBalance({ pageNumber: pageIndex + 1, pageSize: STORE_ADJUSTMENT_PAGE_SIZE, search: emptyToUndefined(search), categoryId: toPositiveInt(categoryId) })
  const rows = data?.items ?? []
  const hasFilter = searchText !== '' || categoryId !== ''
  const totalPages = Math.max(1, Math.ceil((data?.totalCount ?? 0) / STORE_ADJUSTMENT_PAGE_SIZE))
  //#endregion

  //#region Handlers
  const clearFilters = () => { setSearchText(''); setCategoryId(''); setPageIndex(0) }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <FilterBar>
        <InputField id="txtSearchBulkAdjustment" label="Search" placeholder="Search by name or code" value={searchText} onChange={(e) => { setSearchText(e.target.value); setPageIndex(0) }} />
        <Select id="filterBulkAdjustmentCategory" label="Category" placeholder="All" value={categoryId} onChange={(value) => { setCategoryId(value ?? ''); setPageIndex(0) }} options={lookupOptions(options.data?.categories ?? [])} />
        <FilterAction>
          <Button id="btnClearBulkAdjustmentFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={!hasFilter} onClick={clearFilters}>Clear Filters</Button>
        </FilterAction>
      </FilterBar>
      <Show when={isLoading}>
        <PageSpinner />
      </Show>
      <Show when={data && rows.length === 0}>
        <EmptyState title="No Items Found" description="Try a different search or filter, or add the first item." />
      </Show>
      <Show when={rows.length > 0}>
        <PrimaryCard id="cardBulkAdjustment" title="Adjust Many Items" description={`${String(data?.totalCount ?? 0)} Items. Enter the counted quantity of the items you counted and save them together.`}>
          <Stack gap={4}>
            <BulkGridForm key={`${String(resetCount)}-${rows.map((row) => row.id).join('-')}`} rows={rows} pageTitle={pageTitle} onDone={() => { setResetCount((count) => count + 1) }} />
            <Row gap={3} justify="center">
              <Button id="btnBulkAdjustmentPreviousPage" variant="outline" size="sm" startIcon={<Icon as={ChevronLeft} />} disabled={pageIndex === 0 || isFetching} onClick={() => { setPageIndex((current) => current - 1) }}>Previous Page</Button>
              <Text id="txtBulkAdjustmentPageOf">{`Page ${String(pageIndex + 1)} Of ${String(totalPages)}`}</Text>
              <Button id="btnBulkAdjustmentNextPage" variant="outline" size="sm" endIcon={<Icon as={ChevronRight} />} disabled={pageIndex + 1 >= totalPages || isFetching} onClick={() => { setPageIndex((current) => current + 1) }}>Next Page</Button>
            </Row>
          </Stack>
        </PrimaryCard>
      </Show>
    </Stack>
  )
  //#endregion
}
