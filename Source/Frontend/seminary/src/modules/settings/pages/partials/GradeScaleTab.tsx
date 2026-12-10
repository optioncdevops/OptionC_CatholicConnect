import { useEffect, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormRequiredNote, FormSwitch, FormTextField } from '@app/components/formControls'
import { Row, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSettingsChange } from '../../hooks/useSettings'
import { settingsService } from '../../services/settingsService'
import type { GradeScaleInput, GradeScaleRow, GradeValues } from '../../types/Settings.types'
import { toGradeInput, toGradeValues } from '../../utils/settingsUtils'
import { SETTINGS_FIELD_LIMITS, gradeSchema } from '../../validators/Settings.validator'
import { SettingsFormModal } from './SettingsFormModal'

const TITLE = 'Grade Scale'

/** The seminary's grade scale: the letter grades (and P for a Pass/Fail course), each marked passing or not. Only the grade is recorded; there is no GPA (`Settings/SaveGrade`, `DeleteGrade`). */
export function GradeScaleTab({ rows }: { rows: GradeScaleRow[] }) {
  //#region Hooks
  const save = useSettingsChange((input: GradeScaleInput) => settingsService.saveGrade(input))
  const remove = useSettingsChange((id: number) => settingsService.deleteGrade(id))
  //#endregion

  //#region States
  const [editing, setEditing] = useState<GradeScaleRow | null>(null)
  const [open, setOpen] = useState(false)
  const [toDelete, setToDelete] = useState<GradeScaleRow | null>(null)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<GradeValues>({ resolver: zodResolver(gradeSchema), mode: 'onBlur', defaultValues: toGradeValues(null) })
  //#endregion

  //#region Effects
  useEffect(() => { if (open) reset(toGradeValues(editing)) }, [open, editing, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    save.mutate(toGradeInput(editing, values), {
      onSuccess: (result) => { notify.result(TITLE, result); setOpen(false) },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error(TITLE, collectFieldErrorMessages(errors)) })

  const handleDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<GradeScaleRow>[]>(() => [
    { id: 'order', header: 'Order', accessorKey: 'sortOrder' },
    { id: 'grade', header: 'Grade', accessorKey: 'grade' },
    { id: 'description', header: 'Description', accessorFn: (row) => row.description ?? '' },
    { id: 'passing', header: 'Passing', accessorFn: (row) => (row.isPassing ? 'Yes' : 'No'), cell: ({ row }) => <Badge tone={row.original.isPassing ? 'success' : 'danger'} dot>{row.original.isPassing ? 'Yes' : 'No'}</Badge> },
    actionsColumn<GradeScaleRow>((grade) => [
      { key: 'edit', id: 'menuItemEditGrade', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(grade); setOpen(true) } },
      { key: 'delete', id: 'menuItemDeleteGrade', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(grade) } },
    ], (grade) => grade.grade),
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Alert tone="info" title="Grades Only">Faculty enter one grade per course from this scale. The portal keeps the grade and the credit hours; it calculates no GPA.</Alert>
      <DataTable
        id="tblGradeScale"
        columns={columns}
        data={rows}
        getRowId={(row) => String(row.id)}
        searchable={false}
        columnMenu={false}
        toolbarActions={<Row><Button id="btnAddGrade" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setEditing(null); setOpen(true) }}>Add Grade</Button></Row>}
        emptyTitle="No Grades"
      />
      <SettingsFormModal id="dlgGrade" formId="formGrade" open={open} title={editing ? 'Edit Grade' : 'Add Grade'} saving={save.isPending} onClose={() => { setOpen(false) }}>
        <Form id="formGrade" onSubmit={(e) => { void submit(e) }}>
          <FormRequiredNote placement="inline" />
          <FormGrid cols={1}>
            <FormTextField control={control} id="txtGrade" name="grade" label="Grade" placeholder="Enter grade" maxLength={SETTINGS_FIELD_LIMITS.grade} autoFocus required />
            <FormTextField control={control} id="txtGradeDescription" name="description" label="Description" placeholder="Enter description" maxLength={SETTINGS_FIELD_LIMITS.description} />
            <FormSwitch control={control} id="chkGradePassing" name="passing" label="Passing" description="A course with this grade counts as completed." />
          </FormGrid>
        </Form>
      </SettingsFormModal>
      <ConfirmDialog id="dlgDeleteGrade" open={toDelete !== null} title="Delete Grade" message="Are you sure to delete this grade?" recordName={toDelete?.grade} confirmLabel="Delete" tone="danger" loading={remove.isPending} onConfirm={handleDelete} onCancel={() => { setToDelete(null) }} />
    </Stack>
  )
  //#endregion
}
