import { useMemo } from 'react'
import { useFormState, useWatch, type Control, type FieldArrayWithId } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { FormTextField } from '@app/components/form'
import { Show, Stack, Text } from '@app/components/layout'
import type { PledgeFormValues } from '../../types/Commitment.types'
import { COMMITMENT_FIELD_LIMITS, isPledgedLine } from '../../validators/Commitment.validator'

/** A row of the table: a line of the form with the key react-hook-form gives it. */
type LineField = FieldArrayWithId<PledgeFormValues, 'lines', 'fieldKey'>

interface PledgeItemsTableProps {
  control: Control<PledgeFormValues>
  /** The offered items of the event, as rows of the form's `lines`. */
  fields: LineField[]
  /** The earliest committed date (`yyyy-MM-dd`, today). */
  today: string
}

interface CommittedDateCellProps {
  control: Control<PledgeFormValues>
  index: number
  rowId: string
  today: string
}

/** The Committed Date of a line: enabled (and required) only while the line's quantity is above 0. */
function CommittedDateCell({ control, index, rowId, today }: CommittedDateCellProps) {
  //#region Hooks
  const quantity = useWatch({ control, name: `lines.${index}.quantity` })
  //#endregion

  //#region States
  const pledged = isPledgedLine({ quantity })
  //#endregion

  //#region Render
  return (
    <FormTextField
      id={`dtpCommittedDate${rowId}`}
      control={control}
      name={`lines.${index}.committedOn`}
      label="Committed Date"
      hideLabel
      type="date"
      min={today}
      required={pledged}
      disabled={!pledged}
      placeholder="Select committed date"
    />
  )
  //#endregion
}

/**
 * The items of the pledge form (legacy pledge grid): one row per offered item with its Required, Raised (every receipt) and Donated (the
 * caller's receipts) quantities, the Committed Quantity the donor types (0 to 9,999; empty or 0 removes an open pledge) and, for a quantity
 * above 0, the Committed Date (not before today).
 */
export function PledgeItemsTable({ control, fields, today }: PledgeItemsTableProps) {
  //#region Hooks
  const { errors } = useFormState({ control, name: 'lines' })
  //#endregion

  //#region States
  const linesError = errors.lines?.message ?? errors.lines?.root?.message
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<LineField>[]>(() => [
    { id: 'number', header: 'No', cell: ({ row }) => row.index + 1, enableSorting: false },
    { id: 'itemName', header: 'Gift Type', accessorKey: 'itemName', enableSorting: false },
    { id: 'requiredQuantity', header: 'Required Quantity', accessorKey: 'requiredQuantity', enableSorting: false, meta: { align: 'right' } },
    { id: 'raisedQuantity', header: 'Raised Quantity', accessorKey: 'raisedQuantity', enableSorting: false, meta: { align: 'right' } },
    { id: 'donatedQuantity', header: 'Donated Quantity', accessorKey: 'donatedQuantity', enableSorting: false, meta: { align: 'right' } },
    {
      id: 'quantity',
      header: 'Committed Quantity',
      enableSorting: false,
      cell: ({ row }) => (
        <FormTextField
          id={`txtCommittedQuantity${row.id}`}
          control={control}
          name={`lines.${row.index}.quantity`}
          label="Committed Quantity"
          hideLabel
          type="number"
          inputMode="numeric"
          min={COMMITMENT_FIELD_LIMITS.quantityMin}
          max={COMMITMENT_FIELD_LIMITS.quantityMax}
          step={1}
          placeholder="Enter committed quantity"
        />
      ),
    },
    {
      id: 'committedOn',
      header: 'Committed Date',
      enableSorting: false,
      cell: ({ row }) => <CommittedDateCell control={control} index={row.index} rowId={row.id} today={today} />,
    },
  ], [control, today])
  //#endregion

  //#region Render
  return (
    <Stack gap={2}>
      <DataTable
        level="secondary"
        id="tblPledgeItems"
        columns={columns}
        data={fields}
        getRowId={(row) => `Item${String(row.itemId)}`}
        searchable={false}
        columnMenu={false}
        initialPageSize={COMMITMENT_FIELD_LIMITS.linesMax}
        emptyTitle="No Items Offered"
      />
      <Show when={linesError}>
        <Text id="txtPledgeItemsError" tone="danger" size="xs">{linesError}</Text>
      </Show>
    </Stack>
  )
  //#endregion
}
