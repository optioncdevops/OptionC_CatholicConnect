import { useCallback, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { InputField, Select, TextareaField } from '@app/components/formControls'
import { FilterBar, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, PrimaryCard } from '@app/components/ui'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useStockBalance, useStockInBulk, useStoreItemOptions } from '../../hooks/useVirtualStore'
import type { StoreStockInGridRow } from '../../types/VirtualStore.types'
import { STORE_ADJUSTMENT_PAGE_SIZE, STORE_SOURCE_OPTIONS, emptyBulkStockIn, newSubmissionKey, toBulkStockInInput, toStockBalanceQuery } from '../../utils/storeInventoryUtils'
import { lookupOptions } from '../../utils/virtualStoreUtils'
import { STORE_FIELD_LIMITS, STORE_MESSAGES, storeBulkStockInSchema } from '../../validators/VirtualStore.validator'

export interface StockInGridProps {
  pageTitle: string
}

/**
 * The Stock In tab: the items that are not archived in a grid (the default view), 50 to a page (search by name or code, filter by category, sort, all bound on the server), each with its
 * Current Stock and a field for the Received Quantity. The quantities typed for several items, on several pages if need be, are kept until Save, which posts them together in one operation
 * with one source, day, reference and notes: all items or none. The quantities are checked before saving and the submission key changes only after a successful save, so a double press or a
 * retry cannot post the same delivery twice.
 */
export function StockInGrid({ pageTitle }: StockInGridProps) {
  //#region Hooks
  const options = useStoreItemOptions()
  const stockIn = useStockInBulk()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>({ ...INITIAL_TABLE_STATE, pageSize: STORE_ADJUSTMENT_PAGE_SIZE })
  const [categoryId, setCategoryId] = useState('')
  const [values, setValues] = useState(emptyBulkStockIn)
  const [errors, setErrors] = useState<Record<number, string>>({})
  const [sourceError, setSourceError] = useState<string>()
  const [formError, setFormError] = useState<string>()
  const [submissionKey, setSubmissionKey] = useState(newSubmissionKey)
  const { data, isLoading, isFetching, error } = useStockBalance(toStockBalanceQuery({ categoryId, availabilityId: '' }, state))
  const items = useMemo(() => data?.items ?? [], [data])
  //#endregion

  //#region Handlers
  const changeCategory = (value: string | null) => {
    setCategoryId(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const changeReceived = useCallback((itemId: number, quantity: string) => {
    setValues((current) => ({ ...current, received: { ...current.received, [itemId]: quantity } }))
  }, [])

  const cancel = () => {
    setValues(emptyBulkStockIn())
    setErrors({})
    setSourceError(undefined)
    setFormError(undefined)
  }

  const save = async () => {
    if (stockIn.isPending) return
    setFormError(undefined)
    const parsed = storeBulkStockInSchema.safeParse(values)
    if (!parsed.success) {
      const rowErrors: Record<number, string> = {}
      let source: string | undefined
      for (const issue of parsed.error.issues) {
        const [section, key] = issue.path
        if (section === 'received' && typeof key === 'string') rowErrors[toPositiveInt(key) ?? 0] ??= issue.message
        else if (section === 'sourceType') source ??= issue.message
        else setFormError(issue.message)
      }
      setErrors(rowErrors)
      setSourceError(source)
      return
    }
    setErrors({})
    setSourceError(undefined)
    const input = toBulkStockInInput(values, submissionKey)
    if (input.rows.length === 0) {
      setFormError(STORE_MESSAGES.stockInNothingEntered)
      return
    }
    try {
      notify.result(pageTitle, await stockIn.mutateAsync(input))
      setSubmissionKey(newSubmissionKey())
      cancel()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }
  //#endregion

  //#region Columns
  const gridRows = useMemo<StoreStockInGridRow[]>(() => items.map((row) => ({ itemId: row.id, name: row.name, current: row.quantity, received: values.received[row.id] ?? '', error: errors[row.id] })), [items, values.received, errors])

  const columns = useMemo<ColumnDef<StoreStockInGridRow>[]>(() => [
    { id: 'name', header: 'Item Name', accessorKey: 'name' },
    { id: 'quantity', header: 'Current Stock', accessorKey: 'current' },
    {
      id: 'received',
      header: 'Received Quantity',
      enableSorting: false,
      cell: ({ row }) => (
        <InputField
          id={`txtStockInReceived${String(row.original.itemId)}`}
          label={`${row.original.name} Received Quantity`}
          hideLabel
          placeholder="Enter received quantity"
          value={row.original.received}
          error={row.original.error}
          inputMode="numeric"
          autoComplete="off"
          onChange={(e) => { changeReceived(row.original.itemId, e.target.value) }}
        />
      ),
    },
  ], [changeReceived])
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
        <Select id="filterStockInCategory" label="Category" placeholder="All" value={categoryId} onChange={changeCategory} options={lookupOptions(options.data?.categories ?? [])} />
      </FilterBar>
      <Text id="txtStockInHint" tone="muted">{`${String(data?.totalCount ?? 0)} Items. Enter the received quantity of every item that came in, then save them together. Quantities you typed stay while you search or change page.`}</Text>
      <DataTable
        id="tblStockIn"
        columns={columns}
        data={gridRows}
        getRowId={(row) => String(row.itemId)}
        loading={isLoading || isFetching}
        hidePrint
        emptyTitle="No Items Found"
        emptyDescription="Try a different search or filter, or add the first item."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <PrimaryCard id="cardStockInDelivery" title="Delivery Details" description="The same source, day, reference and notes are saved with every item of the delivery.">
        <Stack gap={4}>
          <Grid cols={3}>
            <Select id="ddlStockInSource" label="Source" required placeholder="Select source" value={values.sourceType} error={sourceError} options={STORE_SOURCE_OPTIONS} onChange={(value) => { setValues((current) => ({ ...current, sourceType: value ?? '' })) }} />
            <InputField id="dtpStockInDate" label="Date Received" type="date" placeholder="Select date received, blank is today" value={values.movementDate} onChange={(e) => { setValues((current) => ({ ...current, movementDate: e.target.value })) }} />
            <InputField id="txtStockInReference" label="Reference" placeholder="Enter reference, for example a purchase order" value={values.reference} maxLength={STORE_FIELD_LIMITS.stockReference} autoComplete="off" onChange={(e) => { setValues((current) => ({ ...current, reference: e.target.value })) }} />
          </Grid>
          <TextareaField id="txtaStockInNotes" label="Notes" placeholder="Enter notes" rows={3} value={values.notes} maxLength={STORE_FIELD_LIMITS.stockNotes} onChange={(e) => { setValues((current) => ({ ...current, notes: e.target.value })) }} />
          <Row gap={3} justify="center">
            <Button startIcon={<Icon as={Save} />} id="btnSaveStockIn" variant="primary" loading={stockIn.isPending} disabled={items.length === 0} onClick={() => { void save() }}>Save</Button>
            <Button startIcon={<Icon as={X} />} id="btnCancelStockIn" variant="outline" onClick={cancel} disabled={stockIn.isPending}>Cancel</Button>
          </Row>
        </Stack>
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
