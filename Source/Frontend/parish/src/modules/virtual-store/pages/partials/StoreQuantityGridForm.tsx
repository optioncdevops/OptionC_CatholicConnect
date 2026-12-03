import { useCallback, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { ALL_ROWS_PAGE_SIZE, DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { InputField } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { useUpdateStoreItemQuantities } from '../../hooks/useVirtualStore'
import type { StoreItemRow, StoreQuantityGridFormValues, StoreQuantityGridRow } from '../../types/VirtualStore.types'
import { quantityGridValues, toStoreItemQuantitiesInput } from '../../utils/virtualStoreUtils'
import { STORE_FIELD_LIMITS, storeQuantityGridSchema } from '../../validators/VirtualStore.validator'

export interface StoreQuantityGridFormProps {
  rows: StoreItemRow[]
  pageTitle: string
  /** Called after a successful save and on Cancel: the dialog closes, or the tab starts again from the saved numbers. */
  onClose: () => void
}

/** The grid: one number per item and one reason for all; every number is checked before the one save. A refused save stays on the form. */
export function StoreQuantityGridForm({ rows, pageTitle, onClose }: StoreQuantityGridFormProps) {
  //#region Hooks
  const update = useUpdateStoreItemQuantities()
  //#endregion

  //#region States
  const [values, setValues] = useState<StoreQuantityGridFormValues>(() => quantityGridValues(rows))
  const [errors, setErrors] = useState<Record<number, string>>({})
  const [reasonError, setReasonError] = useState<string>()
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Handlers
  const changeQuantity = useCallback((itemId: number, quantity: string) => {
    setValues((current) => ({ ...current, rows: current.rows.map((row) => (row.itemId === itemId ? { ...row, quantity } : row)) }))
  }, [])

  const save = async () => {
    setFormError(undefined)
    const parsed = storeQuantityGridSchema.safeParse(values)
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
      notify.result(pageTitle, await update.mutateAsync(toStoreItemQuantitiesInput(values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }
  //#endregion

  //#region Columns
  const gridRows = useMemo<StoreQuantityGridRow[]>(() => values.rows.map((row, index) => ({ ...row, error: errors[index] })), [values.rows, errors])

  const columns = useMemo<ColumnDef<StoreQuantityGridRow>[]>(() => [
    { id: 'name', header: 'Item Name', accessorKey: 'name', enableSorting: false },
    {
      id: 'quantity',
      header: 'Quantity Available',
      enableSorting: false,
      cell: ({ row }) => (
        <InputField
          id={`txtStoreGridQuantity${String(row.original.itemId)}`}
          label={`${row.original.name} Quantity Available`}
          hideLabel
          placeholder="Enter quantity available"
          value={row.original.quantity}
          error={row.original.error}
          inputMode="numeric"
          autoComplete="off"
          onChange={(e) => { changeQuantity(row.original.itemId, e.target.value) }}
        />
      ),
    },
  ], [changeQuantity])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={formError}>
        <Alert tone="danger" title={pageTitle}>{formError}</Alert>
      </Show>
      <DataTable id="tblStoreQuantityGrid" level="secondary" columns={columns} data={gridRows} getRowId={(row) => String(row.itemId)} searchable={false} columnMenu={false} hidePrint initialPageSize={ALL_ROWS_PAGE_SIZE} emptyTitle="No Items" emptyDescription="Select items in the Items list first." />
      <InputField id="txtStoreGridReason" label="Reason" placeholder="Enter reason, for example Stock Count" value={values.reason} error={reasonError} maxLength={STORE_FIELD_LIMITS.reason} autoComplete="off" onChange={(e) => { setValues((current) => ({ ...current, reason: e.target.value })) }} />
      <Text size="xs" tone="muted">Every quantity is saved together, with the same reason.</Text>
      <Row gap={3} justify="center">
        <Button startIcon={<Icon as={Save} />} id="btnSaveStoreQuantities" variant="primary" loading={update.isPending} onClick={() => { void save() }}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelStoreQuantities" variant="outline" onClick={onClose} disabled={update.isPending}>Cancel</Button>
      </Row>
    </Stack>
  )
  //#endregion
}
