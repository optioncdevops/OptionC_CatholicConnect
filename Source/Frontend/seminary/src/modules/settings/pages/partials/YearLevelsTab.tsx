import { useEffect, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { ArrowDown, ArrowUp, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormRequiredNote, FormSelect, FormTextField } from '@app/components/formControls'
import { Row } from '@app/components/layout'
import { Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSettingsChange } from '../../hooks/useSettings'
import { settingsService } from '../../services/settingsService'
import type { YearLevel, YearLevelInput, YearLevelMoveInput, YearLevelValues } from '../../types/Settings.types'
import { MINOR_PATHWAY_STAGE_ID, STAGE_OPTIONS, stageLabel, toYearLevelInput, toYearLevelValues } from '../../utils/settingsUtils'
import { SETTINGS_FIELD_LIMITS, yearLevelSchema } from '../../validators/Settings.validator'
import { SettingsFormModal } from './SettingsFormModal'

const TITLE = 'Year Levels'

/** Year levels in their order, each linked to its stage (or the Minor Seminary pathway); add, edit, move up or down, delete (`Settings/SaveYearLevel`, `MoveYearLevel`, `DeleteYearLevel`). */
export function YearLevelsTab({ rows }: { rows: YearLevel[] }) {
  //#region Hooks
  const save = useSettingsChange((input: YearLevelInput) => settingsService.saveYearLevel(input))
  const remove = useSettingsChange((id: number) => settingsService.deleteYearLevel(id))
  const { mutate: move } = useSettingsChange((input: YearLevelMoveInput) => settingsService.moveYearLevel(input))
  //#endregion

  //#region States
  const [editing, setEditing] = useState<YearLevel | null>(null)
  const [open, setOpen] = useState(false)
  const [toDelete, setToDelete] = useState<YearLevel | null>(null)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<YearLevelValues>({ resolver: zodResolver(yearLevelSchema), mode: 'onBlur', defaultValues: toYearLevelValues(null) })
  //#endregion

  //#region Effects
  useEffect(() => { if (open) reset(toYearLevelValues(editing)) }, [open, editing, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    save.mutate(toYearLevelInput(editing, values), {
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
  const firstId = rows[0]?.id
  const lastId = rows[rows.length - 1]?.id
  const columns = useMemo<ColumnDef<YearLevel>[]>(() => [
    { id: 'order', header: 'Order', accessorKey: 'sortOrder' },
    { id: 'name', header: 'Year Level', accessorKey: 'name' },
    { id: 'stage', header: 'Stage', accessorFn: (row) => stageLabel(row.stageId), cell: ({ row }) => <Badge tone={row.original.stageId === MINOR_PATHWAY_STAGE_ID ? 'info' : 'primary'}>{stageLabel(row.original.stageId)}</Badge> },
    actionsColumn<YearLevel>((level) => {
      const report = { onSuccess: (result: { statusCode: number; statusMessage: string }) => { notify.result(TITLE, result) }, onError: (e: unknown) => { notify.failure(TITLE, e) } }
      return [
        { key: 'edit', id: 'menuItemEditYearLevel', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(level); setOpen(true) } },
        { key: 'up', id: 'menuItemMoveUp', label: 'Move Up', icon: <Icon as={ArrowUp} />, disabled: level.id === firstId, disabledReason: 'Already First.', onSelect: () => { move({ id: level.id, step: -1 }, report) } },
        { key: 'down', id: 'menuItemMoveDown', label: 'Move Down', icon: <Icon as={ArrowDown} />, disabled: level.id === lastId, disabledReason: 'Already Last.', onSelect: () => { move({ id: level.id, step: 1 }, report) } },
        { key: 'delete', id: 'menuItemDeleteYearLevel', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', disabled: level.isInUse, disabledReason: 'In Use, Cannot Be Deleted.', onSelect: () => { setToDelete(level) } },
      ]
    }, (level) => level.name),
  ], [firstId, lastId, move])
  //#endregion

  //#region Render
  return (
    <>
      <DataTable
        id="tblYearLevels"
        columns={columns}
        data={rows}
        getRowId={(row) => String(row.id)}
        searchable={false}
        columnMenu={false}
        toolbarActions={<Row><Button id="btnAddYearLevel" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setEditing(null); setOpen(true) }}>Add Year Level</Button></Row>}
        emptyTitle="No Year Levels"
      />
      <SettingsFormModal id="dlgYearLevel" formId="formYearLevel" open={open} title={editing ? 'Edit Year Level' : 'Add Year Level'} saving={save.isPending} onClose={() => { setOpen(false) }}>
        <Form id="formYearLevel" onSubmit={(e) => { void submit(e) }}>
          <FormRequiredNote placement="inline" />
          <FormGrid cols={1}>
            <FormTextField control={control} id="txtYearLevelName" name="name" label="Year Level" placeholder="Enter year level" maxLength={SETTINGS_FIELD_LIMITS.yearLevelName} autoFocus required />
            <FormSelect control={control} id="ddlYearLevelStage" name="stage" label="Stage" placeholder="Select stage" options={STAGE_OPTIONS} required />
          </FormGrid>
        </Form>
      </SettingsFormModal>
      <ConfirmDialog id="dlgDeleteYearLevel" open={toDelete !== null} title="Delete Year Level" message="Are you sure to delete this year level?" recordName={toDelete?.name} confirmLabel="Delete" tone="danger" loading={remove.isPending} onConfirm={handleDelete} onCancel={() => { setToDelete(null) }} />
    </>
  )
  //#endregion
}
