import { useMemo, useRef } from 'react'
import { Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useFieldArray, type Control } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { FormSwitch, FormTextField } from '@app/components/formControls'
import { Button, Icon, SecondaryCard } from '@app/components/ui'
import type { EventFormValues, EventItemFormValues } from '../../types/Event.types'
import { newItemRow } from '../../utils/eventUtils'
import { EVENT_FIELD_LIMITS } from '../../validators/Event.validator'

interface EventItemsTableProps {
  control: Control<EventFormValues>
  /** False when the Admin may only read the event: no add, no remove. */
  canWrite: boolean
}

/**
 * The items of the event form (legacy EMS item grid): one row per item with Item Name, Required Quantity, Purpose, the optional date range and
 * Active; Add Item appends a row (at most 50), Remove takes a row out. The rows are saved with the event: a saved row keeps its `itemId`, a
 * removed one is left out of the list and the API removes it (donations and pledges keep it).
 */
export function EventItemsTable({ control, canWrite }: EventItemsTableProps) {
  //#region Hooks
  const { fields, append, remove } = useFieldArray({ control, name: 'items', keyName: 'fieldKey' })
  //#endregion

  //#region States
  const added = useRef(0)
  const canAdd = canWrite && fields.length < EVENT_FIELD_LIMITS.itemsMax
  //#endregion

  //#region Handlers
  const handleAdd = () => {
    added.current += 1
    append(newItemRow(added.current))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<EventItemFormValues>[]>(() => {
    const indexOf = (row: EventItemFormValues) => fields.findIndex((field) => field.rowKey === row.rowKey)
    return [
      {
        id: 'itemName',
        header: 'Item Name',
        enableSorting: false,
        meta: { minWidth: 'sm' },
        cell: ({ row }) => (
          <FormTextField id={`txtItemName${row.original.rowKey}`} control={control} name={`items.${row.index}.itemName`} label="Item Name" hideLabel required disabled={!canWrite} placeholder="Enter item name" maxLength={EVENT_FIELD_LIMITS.itemName} />
        ),
      },
      {
        id: 'requiredQuantity',
        header: 'Required Quantity',
        enableSorting: false,
        meta: { minWidth: 'sm', wrapHeader: true },
        cell: ({ row }) => (
          <FormTextField
            id={`txtRequiredQuantity${row.original.rowKey}`}
            control={control}
            name={`items.${row.index}.requiredQuantity`}
            label="Required Quantity"
            hideLabel
            required
            disabled={!canWrite}
            inputFormat="integer"
            placeholder="Enter quantity"
          />
        ),
      },
      {
        id: 'purpose',
        header: 'Purpose',
        enableSorting: false,
        meta: { minWidth: 'sm' },
        cell: ({ row }) => (
          <FormTextField id={`txtItemPurpose${row.original.rowKey}`} control={control} name={`items.${row.index}.purpose`} label="Purpose" hideLabel disabled={!canWrite} placeholder="Enter purpose" maxLength={EVENT_FIELD_LIMITS.purpose} />
        ),
      },
      {
        id: 'dateFrom',
        header: 'Date From',
        enableSorting: false,
        meta: { minWidth: 'md' },
        cell: ({ row }) => (
          <FormTextField id={`dtpItemDateFrom${row.original.rowKey}`} control={control} name={`items.${row.index}.dateFrom`} label="Date From" hideLabel type="date" disabled={!canWrite} placeholder="Select date from" />
        ),
      },
      {
        id: 'dateTo',
        header: 'Date To',
        enableSorting: false,
        meta: { minWidth: 'md' },
        cell: ({ row }) => (
          <FormTextField id={`dtpItemDateTo${row.original.rowKey}`} control={control} name={`items.${row.index}.dateTo`} label="Date To" hideLabel type="date" disabled={!canWrite} placeholder="Select date to" />
        ),
      },
      {
        id: 'isActive',
        header: 'Active',
        enableSorting: false,
        cell: ({ row }) => <FormSwitch id={`chkItemActive${row.original.rowKey}`} control={control} name={`items.${row.index}.isActive`} label="Active" hideLabel disabled={!canWrite} />,
      },
      ...(canWrite
        ? [actionsColumn<EventItemFormValues>((row) => [
            { key: 'remove', id: 'menuItemRemoveEventItem', label: 'Remove', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { remove(indexOf(row)) } },
          ])]
        : []),
    ]
  }, [control, fields, canWrite, remove])
  //#endregion

  //#region Render
  return (
    <SecondaryCard
      id="cardEventItems"
      actions={<Button id="btnAddEventItem" size="sm" startIcon={<Icon as={Plus} />} disabled={!canAdd} onClick={handleAdd}>Add Item</Button>}
    >
      <DataTable
        level="tertiary"
        id="tblEventItems"
        columns={columns}
        data={fields}
        getRowId={(row) => row.rowKey}
        searchable={false}
        columnMenu={false}
        initialPageSize={EVENT_FIELD_LIMITS.itemsMax}
        emptyTitle="No Items Added"
        emptyDescription={canWrite ? 'Add the items the event needs.' : undefined}
      />
    </SecondaryCard>
  )
  //#endregion
}
