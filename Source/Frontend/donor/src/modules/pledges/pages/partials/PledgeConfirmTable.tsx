import { useMemo } from 'react'
import { useFormState, type Control, type FieldArrayWithId } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { FormNativeSelect, FormTextField, type Option } from '@app/components/form'
import { Show, Stack, Text } from '@app/components/layout'
import { formatDate } from '@app/utilities/dateFormat'
import type { PledgeConfirmFormValues } from '../../types/Pledge.types'
import { PLEDGE_FIELD_LIMITS } from '../../validators/Pledge.validator'

/** A row of the table: a pledge line of the form with the key react-hook-form gives it. */
type LineField = FieldArrayWithId<PledgeConfirmFormValues, 'lines', 'fieldKey'>

interface PledgeConfirmTableProps {
  control: Control<PledgeConfirmFormValues>
  /** The donor's open pledges, as rows of the form's `lines`. */
  fields: LineField[]
  /** The Admins of the organisation (Received By). */
  receivers: Option[]
}

/**
 * The pledges of Confirm Donation (legacy confirm grid): one row per open pledge with its Required and Committed quantities and date, the
 * Received Quantity (1 to 9,999), the Estimate Amount and the Admin who received it. Only the rows given a quantity are sent.
 */
export function PledgeConfirmTable({ control, fields, receivers }: PledgeConfirmTableProps) {
  //#region Hooks
  const { errors } = useFormState({ control, name: 'lines' })
  //#endregion

  //#region States
  const linesError = errors.lines?.message ?? errors.lines?.root?.message
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<LineField>[]>(() => [
    { id: 'number', header: 'No', cell: ({ row }) => row.index + 1, enableSorting: false },
    { id: 'itemName', header: 'Gift Name', accessorKey: 'itemName', enableSorting: false },
    { id: 'requiredQuantity', header: 'Required Quantity', accessorKey: 'requiredQuantity', enableSorting: false, meta: { align: 'right' } },
    { id: 'committedQuantity', header: 'Committed Quantity', accessorKey: 'committedQuantity', enableSorting: false, meta: { align: 'right' } },
    { id: 'committedOn', header: 'Committed Date', accessorFn: (row) => formatDate(row.committedOn), enableSorting: false },
    {
      id: 'quantity',
      header: 'Received Quantity',
      enableSorting: false,
      cell: ({ row }) => (
        <FormTextField
          id={`txtReceivedQuantity${row.id}`}
          control={control}
          name={`lines.${row.index}.quantity`}
          label="Received Quantity"
          hideLabel
          type="number"
          inputMode="numeric"
          min={PLEDGE_FIELD_LIMITS.quantityMin}
          max={PLEDGE_FIELD_LIMITS.quantityMax}
          step={1}
          placeholder="Enter received quantity"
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
          min={PLEDGE_FIELD_LIMITS.estimateMin}
          max={PLEDGE_FIELD_LIMITS.estimateMax}
          step={0.01}
          placeholder="Enter estimate amount"
        />
      ),
    },
    {
      id: 'receivedBy',
      header: 'Received By',
      enableSorting: false,
      cell: ({ row }) => (
        <FormNativeSelect
          id={`ddlReceivedBy${row.id}`}
          control={control}
          name={`lines.${row.index}.receivedBy`}
          aria-label="Received By"
          placeholder="Select received by"
          options={receivers}
        />
      ),
    },
  ], [control, receivers])
  //#endregion

  //#region Render
  return (
    <Stack gap={2}>
      <DataTable
        id="tblConfirmPledges"
        columns={columns}
        data={fields}
        getRowId={(row) => `Pledge${String(row.commitmentId)}`}
        searchable={false}
        columnMenu={false}
        initialPageSize={PLEDGE_FIELD_LIMITS.linesMax}
        emptyTitle="No Open Pledges"
      />
      <Show when={linesError}>
        <Text id="txtConfirmPledgesError" tone="danger" size="xs">{linesError}</Text>
      </Show>
    </Stack>
  )
  //#endregion
}
