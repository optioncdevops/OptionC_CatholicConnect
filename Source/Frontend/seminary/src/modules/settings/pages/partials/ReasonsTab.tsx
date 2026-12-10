import { useEffect, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormCheckboxGroup, FormGrid, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Row } from '@app/components/layout'
import { Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSettingsChange } from '../../hooks/useSettings'
import { settingsService } from '../../services/settingsService'
import type { MasterValue, MasterValueInput, ReasonValues } from '../../types/Settings.types'
import { REASON_USE_OPTIONS, reasonUseLabels, toReasonInput, toReasonValues } from '../../utils/settingsUtils'
import { SETTINGS_FIELD_LIMITS, reasonSchema } from '../../validators/Settings.validator'
import { SettingsFormModal } from './SettingsFormModal'

const TITLE = 'Reason Categories'

/** The categories Change Status offers for a leave of absence, a withdrawal or a dismissal; none ticked = every change. Master type 3 (`Settings/SaveMasterValue`, `DeleteMasterValue`). */
export function ReasonsTab({ rows }: { rows: MasterValue[] }) {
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
  const { control, handleSubmit, reset } = useForm<ReasonValues>({ resolver: zodResolver(reasonSchema), mode: 'onBlur', defaultValues: toReasonValues(null) })
  //#endregion

  //#region Effects
  useEffect(() => { if (open) reset(toReasonValues(editing)) }, [open, editing, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    save.mutate(toReasonInput(editing, values), {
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
    { id: 'name', header: 'Category', accessorKey: 'value' },
    { id: 'appliesTo', header: 'Used For', accessorFn: (row) => reasonUseLabels(row.appliesTo).join(', ') || 'Every Change', cell: ({ row }) => <Row gap={1} wrap>{(reasonUseLabels(row.original.appliesTo).length > 0 ? reasonUseLabels(row.original.appliesTo) : ['Every Change']).map((use) => <Badge key={use}>{use}</Badge>)}</Row> },
    actionsColumn<MasterValue>((reason) => [
      { key: 'edit', id: 'menuItemEditReason', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(reason); setOpen(true) } },
      { key: 'delete', id: 'menuItemDeleteReason', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(reason) } },
    ], (reason) => reason.value),
  ], [])
  //#endregion

  //#region Render
  return (
    <>
      <DataTable
        id="tblReasons"
        columns={columns}
        data={rows}
        getRowId={(row) => String(row.id)}
        searchable={false}
        columnMenu={false}
        toolbarActions={<Row><Button id="btnAddReason" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setEditing(null); setOpen(true) }}>Add Category</Button></Row>}
        emptyTitle="No Categories"
      />
      <SettingsFormModal id="dlgReason" formId="formReason" open={open} title={editing ? 'Edit Category' : 'Add Category'} saving={save.isPending} onClose={() => { setOpen(false) }}>
        <Form id="formReason" onSubmit={(e) => { void submit(e) }}>
          <FormRequiredNote placement="inline" />
          <FormGrid cols={1}>
            <FormTextField control={control} id="txtReasonName" name="name" label="Category" placeholder="Enter category" maxLength={SETTINGS_FIELD_LIMITS.value} autoFocus required />
            <FormCheckboxGroup control={control} id="chkReasonUses" name="appliesTo" legend="Used For" options={REASON_USE_OPTIONS} />
          </FormGrid>
        </Form>
      </SettingsFormModal>
      <ConfirmDialog id="dlgDeleteReason" open={toDelete !== null} title="Delete Category" message="Are you sure to delete this category?" recordName={toDelete?.value} confirmLabel="Delete" tone="danger" loading={remove.isPending} onConfirm={handleDelete} onCancel={() => { setToDelete(null) }} />
    </>
  )
  //#endregion
}
