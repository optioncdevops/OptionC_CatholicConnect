import { useMemo } from 'react'
import { useFormState, type Control, type FieldArrayWithId } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { FormTextField } from '@app/components/form'
import { Show, Stack, Text } from '@app/components/layout'
import type { InHandFormValues } from '../../types/Donation.types'
import { DONATION_FIELD_LIMITS } from '../../validators/Donation.validator'

/** A row of the table: an in-kind line of the form with the key react-hook-form gives it. */
type LineField = FieldArrayWithId<InHandFormValues, 'lines', 'fieldKey'>

interface InKindGiftsTableProps {
  control: Control<InHandFormValues>
  /** The offered items of the chosen event, as rows of the form's `lines`. */
  fields: LineField[]
}

/**
 * In Kind Gifts (legacy table of the in-hand form for an event with offered items): one row per offered item with its Required Quantity, the
 * Contribution Quantity (1 to 9,999) and the Estimate Amount the Admin types. Only the rows given a quantity are sent, each with its item id.
 */
export function InKindGiftsTable({ control, fields }: InKindGiftsTableProps) {
  //#region Hooks
  const { errors } = useFormState({ control, name: 'lines' })
  //#endregion

  //#region States
  const linesError = errors.lines?.message ?? errors.lines?.root?.message
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<LineField>[]>(() => [
    { id: 'itemName', header: 'Item', accessorKey: 'itemName', enableSorting: false },
    { id: 'requiredQuantity', header: 'Required Quantity', accessorKey: 'requiredQuantity', enableSorting: false, meta: { align: 'right' } },
    {
      id: 'quantity',
      header: 'Contribution Quantity',
      enableSorting: false,
      cell: ({ row }) => (
        <FormTextField
          id={`txtContributionQuantity${row.id}`}
          control={control}
          name={`lines.${row.index}.quantity`}
          label="Contribution Quantity"
          hideLabel
          type="number"
          min={DONATION_FIELD_LIMITS.quantityMin}
          max={DONATION_FIELD_LIMITS.quantityMax}
          step={1}
          placeholder="Enter contribution quantity"
        />
      ),
    },
    {
      id: 'estimatedAmount',
      header: 'Estimate Amount',
      enableSorting: false,
      cell: ({ row }) => (
        <FormTextField
          id={`txtEstimateAmount${row.id}`}
          control={control}
          name={`lines.${row.index}.estimatedAmount`}
          label="Estimate Amount"
          hideLabel
          type="number"
          min={DONATION_FIELD_LIMITS.estimateMin}
          max={DONATION_FIELD_LIMITS.estimateMax}
          step={0.01}
          placeholder="Enter estimate amount"
        />
      ),
    },
  ], [control])
  //#endregion

  //#region Render
  return (
    <Stack gap={2}>
      <DataTable
        level="secondary"
        id="tblInKindGifts"
        columns={columns}
        data={fields}
        getRowId={(row) => `Item${String(row.itemId)}`}
        searchable={false}
        columnMenu={false}
        initialPageSize={DONATION_FIELD_LIMITS.linesMax}
        emptyTitle="No Items Offered"
      />
      <Show when={linesError}>
        <Text id="txtInKindGiftsError" tone="danger" size="xs">{linesError}</Text>
      </Show>
    </Stack>
  )
  //#endregion
}
