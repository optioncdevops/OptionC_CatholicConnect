import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useFieldArray, type Control } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Button, Icon, SecondaryCard } from '@app/components/ui'
import type { ReligiousEducationFormRow, ReligiousPersonFormValues, ReligiousPersonOptions } from '../../types/ReligiousPerson.types'
import { RELIGIOUS_FIELD_LIMITS } from '../../validators/ReligiousPerson.validator'
import { EducationDialog } from './EducationDialog'

/** A grid row: the form row and the stable key react-hook-form gives it. */
type EducationGridRow = ReligiousEducationFormRow & { key: string; index: number }

export interface EducationCardProps {
  control: Control<ReligiousPersonFormValues>
  options: ReligiousPersonOptions
  canWrite: boolean
  pageTitle: string
}

/** The Education grid of the person form (legacy Education tab): the rows are added, edited and removed here and saved with the form (at most 30). */
export function EducationCard({ control, options, canWrite, pageTitle }: EducationCardProps) {
  //#region Hooks
  const { fields, append, update, remove } = useFieldArray({ control, name: 'educations', keyName: 'key' })
  //#endregion

  //#region States
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editIndex, setEditIndex] = useState<number>()
  //#endregion

  //#region Handlers
  const close = () => { setDialogOpen(false); setEditIndex(undefined) }
  const save = (row: ReligiousEducationFormRow) => {
    if (editIndex === undefined) append(row)
    else update(editIndex, row)
    close()
  }
  //#endregion

  //#region Columns
  const rows = useMemo<EducationGridRow[]>(() => fields.map((field, index) => ({ ...field, index })), [fields])
  const columns = useMemo<ColumnDef<EducationGridRow>[]>(() => [
    { id: 'level', header: 'Education Level', accessorKey: 'educationLevelName', enableSorting: false },
    { id: 'program', header: 'Program', accessorFn: (row) => row.educationProgramName || '-', enableSorting: false },
    { id: 'institution', header: 'Institution', accessorKey: 'institution', enableSorting: false },
    { id: 'year', header: 'Year Of Passing', accessorKey: 'yearOfPassing', enableSorting: false },
    actionsColumn<EducationGridRow>((row) => (canWrite
      ? [
          { key: 'edit', id: 'menuItemEditEducation', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditIndex(row.index); setDialogOpen(true) } },
          { key: 'delete', id: 'menuItemDeleteEducation', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { remove(row.index) } },
        ]
      : [])),
  ], [canWrite, remove])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <SecondaryCard
        title="Education"
        actions={canWrite && fields.length < RELIGIOUS_FIELD_LIMITS.maxGridRows ? <Button size="sm" id="btnAddEducation" startIcon={<Icon as={Plus} />} onClick={() => { setEditIndex(undefined); setDialogOpen(true) }}>Add Education</Button> : undefined}
      >
        <DataTable level="tertiary"
          id="tblEducation"
          columns={columns}
          data={rows}
          getRowId={(row) => row.key}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Education Added"
          emptyDescription={canWrite ? 'Add the education of the person.' : 'No education is recorded.'}
        />
      </SecondaryCard>
      <Show when={dialogOpen}>
        <EducationDialog open={dialogOpen} row={editIndex === undefined ? undefined : fields[editIndex]} options={options} pageTitle={pageTitle} onSave={save} onClose={close} />
      </Show>
    </Stack>
  )
  //#endregion
}
