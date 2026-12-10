import { useEffect, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Row } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSettingsChange } from '../../hooks/useSettings'
import { settingsService } from '../../services/settingsService'
import type { MasterValue, MasterValueInput, NameValues } from '../../types/Settings.types'
import { MASTER_TYPE, toMasterValueInput } from '../../utils/settingsUtils'
import { SETTINGS_FIELD_LIMITS, nameSchema } from '../../validators/Settings.validator'
import { SettingsFormModal } from './SettingsFormModal'

const TITLE = 'Course Areas'

/** The areas a course belongs to (Philosophy, Theology, Scripture ...); Add Course picks one. Master type 1 (`Settings/SaveMasterValue`, `DeleteMasterValue`). */
export function CourseAreasTab({ rows }: { rows: MasterValue[] }) {
  //#region Hooks
  const save = useSettingsChange((input: MasterValueInput) => settingsService.saveMasterValue(input))
  const remove = useSettingsChange((id: number) => settingsService.deleteMasterValue(id))
  //#endregion

  //#region States
  const [editing, setEditing] = useState<MasterValue | null>(null)
  const [open, setOpen] = useState(false)
  const [toDelete, setToDelete] = useState<MasterValue | null>(null)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<NameValues>({ resolver: zodResolver(nameSchema), mode: 'onBlur', defaultValues: { name: '' } })
  //#endregion

  //#region Effects
  useEffect(() => { if (open) reset({ name: editing?.value ?? '' }) }, [open, editing, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    save.mutate(toMasterValueInput(MASTER_TYPE.courseArea, editing, values.name), {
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
  const columns = useMemo<ColumnDef<MasterValue>[]>(() => [
    { id: 'name', header: 'Course Area', accessorKey: 'value' },
    actionsColumn<MasterValue>((area) => [
      { key: 'edit', id: 'menuItemEditCourseArea', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(area); setOpen(true) } },
      { key: 'delete', id: 'menuItemDeleteCourseArea', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(area) } },
    ], (area) => area.value),
  ], [])
  //#endregion

  //#region Render
  return (
    <>
      <DataTable
        id="tblCourseAreas"
        columns={columns}
        data={rows}
        getRowId={(row) => String(row.id)}
        searchable={false}
        columnMenu={false}
        toolbarActions={<Row><Button id="btnAddCourseArea" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setEditing(null); setOpen(true) }}>Add Course Area</Button></Row>}
        emptyTitle="No Course Areas"
      />
      <SettingsFormModal id="dlgCourseArea" formId="formCourseArea" open={open} title={editing ? 'Edit Course Area' : 'Add Course Area'} saving={save.isPending} onClose={() => { setOpen(false) }}>
        <Form id="formCourseArea" onSubmit={(e) => { void submit(e) }}>
          <FormRequiredNote placement="inline" />
          <FormGrid cols={1}>
            <FormTextField control={control} id="txtCourseAreaName" name="name" label="Course Area" placeholder="Enter course area" maxLength={SETTINGS_FIELD_LIMITS.value} autoFocus required />
          </FormGrid>
        </Form>
      </SettingsFormModal>
      <ConfirmDialog id="dlgDeleteCourseArea" open={toDelete !== null} title="Delete Course Area" message="Are you sure to delete this course area?" recordName={toDelete?.value} confirmLabel="Delete" tone="danger" loading={remove.isPending} onConfirm={handleDelete} onCancel={() => { setToDelete(null) }} />
    </>
  )
  //#endregion
}
