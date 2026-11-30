import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useFieldArray, type Control } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Button, Icon, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import type { ReligiousFormationFormRow, ReligiousPersonFormValues, ReligiousPersonOptions } from '../../types/ReligiousPerson.types'
import { RELIGIOUS_FIELD_LIMITS } from '../../validators/ReligiousPerson.validator'
import { FormationDialog } from './FormationDialog'

/** A grid row: the form row and the stable key react-hook-form gives it. */
type FormationGridRow = ReligiousFormationFormRow & { key: string; index: number }

export interface FormationCardProps {
  control: Control<ReligiousPersonFormValues>
  options: ReligiousPersonOptions
  canWrite: boolean
  pageTitle: string
}

/** The Formation grid of the person form (legacy Formation tab): the rows are added, edited and removed here and saved with the form (at most 30). */
export function FormationCard({ control, options, canWrite, pageTitle }: FormationCardProps) {
  //#region Hooks
  const { fields, append, update, remove } = useFieldArray({ control, name: 'formations', keyName: 'key' })
  //#endregion

  //#region States
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editIndex, setEditIndex] = useState<number>()
  //#endregion

  //#region Handlers
  const close = () => { setDialogOpen(false); setEditIndex(undefined) }
  const save = (row: ReligiousFormationFormRow) => {
    if (editIndex === undefined) append(row)
    else update(editIndex, row)
    close()
  }
  //#endregion

  //#region Columns
  const rows = useMemo<FormationGridRow[]>(() => fields.map((field, index) => ({ ...field, index })), [fields])
  const columns = useMemo<ColumnDef<FormationGridRow>[]>(() => [
    { id: 'institution', header: 'Institution', accessorKey: 'institution', enableSorting: false },
    { id: 'stage', header: 'Stage', accessorKey: 'formationStageName', enableSorting: false },
    { id: 'dateFrom', header: 'Date From', accessorFn: (row) => formatDate(row.dateFrom), enableSorting: false },
    { id: 'dateTo', header: 'Date To', accessorFn: (row) => formatDate(row.dateTo), enableSorting: false },
    { id: 'place', header: 'Place', accessorFn: (row) => row.place || '-', enableSorting: false },
    actionsColumn<FormationGridRow>((row) => (canWrite
      ? [
          { key: 'edit', id: 'menuItemEditFormation', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditIndex(row.index); setDialogOpen(true) } },
          { key: 'delete', id: 'menuItemDeleteFormation', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { remove(row.index) } },
        ]
      : [])),
  ], [canWrite, remove])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <SecondaryCard
        title="Formation"
        actions={canWrite && fields.length < RELIGIOUS_FIELD_LIMITS.maxGridRows ? <Button size="sm" id="btnAddFormation" startIcon={<Icon as={Plus} />} onClick={() => { setEditIndex(undefined); setDialogOpen(true) }}>Add Formation</Button> : undefined}
      >
        <DataTable level="tertiary"
          id="tblFormation"
          columns={columns}
          data={rows}
          getRowId={(row) => row.key}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Formation Added"
          emptyDescription={canWrite ? 'Add the formation of the person.' : 'No formation is recorded.'}
        />
      </SecondaryCard>
      <Show when={dialogOpen}>
        <FormationDialog open={dialogOpen} row={editIndex === undefined ? undefined : fields[editIndex]} options={options} pageTitle={pageTitle} onSave={save} onClose={close} />
      </Show>
    </Stack>
  )
  //#endregion
}
