import { useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Pencil, Plus, Save, Trash2, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { FormSection, FormSelect, FormTextField } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { formatDate, todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import type { PriestFormationRow, PriestLookup } from '../../types/Priest.types'
import { nextRowKey, toSelectOptions } from '../../utils/priestUtils'
import { PRIEST_FIELD_LIMITS, formationRowSchema } from '../../validators/Priest.validator'

type FormationDialogValues = Omit<PriestFormationRow, 'key' | 'formationStageName'>

const EMPTY_DIALOG: FormationDialogValues = { formationStageId: '', institution: '', dateFrom: '', dateTo: '', place: '', head: '' }

interface FormationDialogProps {
  /** The row being edited, or undefined for a new one. */
  row: PriestFormationRow | undefined
  stages: readonly PriestLookup[]
  /** The page title: the title of the toast that lists the invalid fields. */
  pageTitle: string
  onSave: (values: FormationDialogValues) => void
  onClose: () => void
}

/** The dialog of one formation row. It is mounted only while open, so it always starts from the row being edited. */
function FormationDialog({ row, stages, pageTitle, onSave, onClose }: FormationDialogProps) {
  const { control, handleSubmit } = useForm<FormationDialogValues>({
    mode: 'onChange',
    resolver: zodResolver(formationRowSchema),
    defaultValues: row ? { formationStageId: row.formationStageId, institution: row.institution, dateFrom: row.dateFrom, dateTo: row.dateTo, place: row.place, head: row.head } : EMPTY_DIALOG,
  })
  const submit = handleSubmit(onSave, (errors: FieldErrors<FormationDialogValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) })
  const today = todayIsoDate()

  return (
    <Modal
      id="dlgPriestFormation"
      open
      onClose={onClose}
      title={row ? 'Edit Formation' : 'Add Formation'}
      footer={(
        <>
          <Button id="btnSaveFormation" variant="primary" startIcon={<Icon as={Save} />} onClick={() => { void submit() }}>Save</Button>
          <Button id="btnCancelFormation" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormTextField id="txtFormationInstitution" control={control} name="institution" label="Institution" required autoFocus placeholder="Enter institution" maxLength={PRIEST_FIELD_LIMITS.institution} />
        <FormSelect id="ddlFormationStage" control={control} name="formationStageId" label="Stage" required placeholder="Select stage" options={toSelectOptions(stages)} />
        <FormTextField id="txtFormationHead" control={control} name="head" label="Head of Institution" required placeholder="Enter head of institution" maxLength={PRIEST_FIELD_LIMITS.head} />
        <FormTextField id="dtpFormationDateFrom" control={control} name="dateFrom" label="Date From" type="date" explainYearRange required placeholder="Select date from" max={today} />
        <FormTextField id="dtpFormationDateTo" control={control} name="dateTo" label="Date To" type="date" explainYearRange required placeholder="Select date to" max={today} />
        <FormTextField id="txtFormationPlace" control={control} name="place" label="Name of The Place" placeholder="Enter name of the place" maxLength={PRIEST_FIELD_LIMITS.formationPlace} />
      </Stack>
    </Modal>
  )
}

export interface PriestFormationTabProps {
  /** The page title of the Pastor form, the title of its toasts. */
  pageTitle: string
  rows: readonly PriestFormationRow[]
  onChange: (rows: PriestFormationRow[]) => void
  stages: readonly PriestLookup[]
  canWrite: boolean
}

/** The Formation tab of the pastor form: the grid of formation rows and the dialog that adds or edits one. The rows live in the form and are saved with the pastor. */
export function PriestFormationTab({ rows, onChange, stages, pageTitle, canWrite }: PriestFormationTabProps) {
  //#region States
  const [editing, setEditing] = useState<string | 'new' | null>(null)
  //#endregion

  //#region Handlers
  const handleSave = (values: FormationDialogValues) => {
    const stage = stages.find((candidate) => idToText(candidate.id) === values.formationStageId)
    const key = editing !== null && editing !== 'new' ? editing : nextRowKey(rows)
    const saved: PriestFormationRow = { key, ...values, formationStageName: stage?.name ?? '', institution: values.institution.trim(), head: values.head.trim() }
    onChange(editing === 'new' ? [...rows, saved] : rows.map((candidate) => (candidate.key === key ? saved : candidate)))
    setEditing(null)
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<PriestFormationRow>[]>(() => [
    { id: 'institution', header: 'Institution', accessorKey: 'institution' },
    { id: 'formationStageName', header: 'Stage', accessorKey: 'formationStageName' },
    { id: 'dateFrom', header: 'Date From', accessorFn: (formation) => formatDate(formation.dateFrom) },
    { id: 'dateTo', header: 'Date To', accessorFn: (formation) => formatDate(formation.dateTo) },
    { id: 'place', header: 'Place', accessorFn: (formation) => formation.place || '-' },
    ...(canWrite
      ? [actionsColumn<PriestFormationRow>((formation) => [
          { key: 'edit', id: 'menuItemEditFormation', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(formation.key) } },
          { key: 'delete', id: 'menuItemDeleteFormation', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { onChange(rows.filter((candidate) => candidate.key !== formation.key)) } },
        ])]
      : []),
  ], [canWrite, onChange, rows])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <FormSection level="secondary" id="sectionFormationRows" title="Formation" actions={canWrite ? <Button size="sm" id="btnAddFormation" startIcon={<Icon as={Plus} />} onClick={() => { setEditing('new') }}>Add Formation</Button> : undefined}>
        <DataTable level="tertiary" id="tblPriestFormation" columns={columns} data={[...rows]} getRowId={(formation) => formation.key} searchable={false} columnMenu={false} emptyTitle="No Formation Added" />
      </FormSection>
      <Show when={editing !== null}>
        <FormationDialog row={editing === 'new' ? undefined : rows.find((candidate) => candidate.key === editing)} stages={stages} pageTitle={pageTitle} onSave={handleSave} onClose={() => { setEditing(null) }} />
      </Show>
    </Stack>
  )
  //#endregion
}
