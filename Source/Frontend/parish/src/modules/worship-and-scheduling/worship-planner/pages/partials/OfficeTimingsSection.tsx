import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useFieldArray, type Control } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { FormSection } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import type { OfficeTimingFormRow, WorshipSettingFormValues } from '../../types/WorshipPlanner.types'
import { sortOfficeTimingRows } from '../../utils/worshipPlannerUtils'
import { WORSHIP_FIELD_LIMITS } from '../../validators/WorshipPlanner.validator'
import { OfficeTimingDialog } from './OfficeTimingDialog'

/** A grid row: the form row, the stable key react-hook-form gives it and its index in the form. */
type OfficeTimingGridRow = OfficeTimingFormRow & { key: string; index: number }

export interface OfficeTimingsSectionProps {
  control: Control<WorshipSettingFormValues>
  canWrite: boolean
  pageTitle: string
}

/**
 * Parish Office Timings of the Worship Settings page (script 887): the opening periods of the parish office, added, edited and removed here and saved with
 * the settings (at most 21; a day may have more than one period, a day without one is closed). My Parish Profile shows them to the members.
 */
export function OfficeTimingsSection({ control, canWrite, pageTitle }: OfficeTimingsSectionProps) {
  //#region Hooks
  const { fields, append, update, remove } = useFieldArray({ control, name: 'officeTimings', keyName: 'key' })
  //#endregion

  //#region States
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editIndex, setEditIndex] = useState<number>()
  //#endregion

  //#region Handlers
  const close = () => { setDialogOpen(false); setEditIndex(undefined) }
  const save = (row: OfficeTimingFormRow) => {
    if (editIndex === undefined) append(row)
    else update(editIndex, row)
    close()
  }
  //#endregion

  //#region Columns
  const rows = useMemo<OfficeTimingGridRow[]>(() => sortOfficeTimingRows(fields.map((field, index) => ({ ...field, index }))), [fields])
  const columns = useMemo<ColumnDef<OfficeTimingGridRow>[]>(() => [
    { id: 'day', header: 'Day', accessorKey: 'dayName', enableSorting: false },
    { id: 'opensAt', header: 'Opening Time', accessorKey: 'opensAt', enableSorting: false },
    { id: 'closesAt', header: 'Closing Time', accessorKey: 'closesAt', enableSorting: false },
    actionsColumn<OfficeTimingGridRow>((row) => (canWrite
      ? [
          { key: 'edit', id: 'menuItemEditOfficeTiming', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditIndex(row.index); setDialogOpen(true) } },
          { key: 'delete', id: 'menuItemDeleteOfficeTiming', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { remove(row.index) } },
        ]
      : [])),
  ], [canWrite, remove])
  //#endregion

  //#region Render
  return (
    <FormSection
      id="sectionOfficeTimings"
      title="Parish Office Timings"
      description="The opening hours of the parish office, shown to the members on My Parish Profile. A day without a timing is shown as closed."
    >
      <DataTable level="tertiary"
        id="tblOfficeTimings"
        columns={columns}
        data={rows}
        getRowId={(row) => row.key}
        searchable={false}
        columnMenu={false}
        toolbarActions={canWrite && fields.length < WORSHIP_FIELD_LIMITS.officeTimingsMax ? <Button size="sm" id="btnAddOfficeTiming" startIcon={<Icon as={Plus} />} onClick={() => { setEditIndex(undefined); setDialogOpen(true) }}>Add Timing</Button> : undefined}
        emptyTitle="No Office Timings Added"
        emptyDescription={canWrite ? 'Add the opening hours of the parish office.' : 'No office timings are recorded.'}
      />
      <Show when={dialogOpen}>
        <OfficeTimingDialog open={dialogOpen} row={editIndex === undefined ? undefined : fields[editIndex]} pageTitle={pageTitle} onSave={save} onClose={close} />
      </Show>
    </FormSection>
  )
  //#endregion
}
