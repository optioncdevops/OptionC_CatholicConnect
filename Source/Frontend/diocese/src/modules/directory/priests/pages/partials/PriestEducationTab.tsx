import { useCallback, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Pencil, Plus, Save, Trash2, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors, type Resolver } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { FormSection, FormSelect, FormTextField, FormTextarea } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { idToText } from '@app/utilities/valueConvert'
import type { PriestEducationLevelOption, PriestEducationProgramOption, PriestEducationRow } from '../../types/Priest.types'
import { levelHasPrograms, nextRowKey, toProgramOptions, toSelectOptions } from '../../utils/priestUtils'
import { PRIEST_FIELD_LIMITS, educationRowSchema } from '../../validators/Priest.validator'

type EducationDialogValues = Omit<PriestEducationRow, 'key' | 'educationLevelName' | 'educationProgramName'>

const EMPTY_DIALOG: EducationDialogValues = { educationLevelId: '', educationProgramId: '', institution: '', yearOfPassing: '', notes: '' }

interface EducationDialogProps {
  /** The row being edited, or undefined for a new one. */
  row: PriestEducationRow | undefined
  levels: readonly PriestEducationLevelOption[]
  programs: readonly PriestEducationProgramOption[]
  /** The page title: the title of the toast that lists the invalid fields. */
  pageTitle: string
  onSave: (values: EducationDialogValues) => void
  onClose: () => void
}

/** The dialog of one education row. It is mounted only while open, so it always starts from the row being edited. */
function EducationDialog({ row, levels, programs, pageTitle, onSave, onClose }: EducationDialogProps) {
  const resolver = useMemo<Resolver<EducationDialogValues>>(
    () => (values, context, options) => zodResolver(educationRowSchema(levelHasPrograms(levels, values.educationLevelId)))(values, context, options),
    [levels],
  )
  const { control, handleSubmit, setValue } = useForm<EducationDialogValues>({
    mode: 'onChange',
    resolver,
    defaultValues: row ? { educationLevelId: row.educationLevelId, educationProgramId: row.educationProgramId, institution: row.institution, yearOfPassing: row.yearOfPassing, notes: row.notes } : EMPTY_DIALOG,
  })
  const [levelId, programId] = useWatch({ control, name: ['educationLevelId', 'educationProgramId'] })
  const needsProgram = levelHasPrograms(levels, levelId)
  // A program belongs to one level: when the level changes, a program of another level is cleared.
  const programIsStale = programId !== '' && !programs.some((program) => idToText(program.id) === programId && idToText(program.educationLevelId) === levelId)
  const clearProgram = useCallback(() => { setValue('educationProgramId', '', { shouldDirty: true }) }, [setValue])
  useClearStaleValue(programIsStale, programId !== '', clearProgram)
  const submit = handleSubmit(onSave, (errors: FieldErrors<EducationDialogValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) })

  return (
    <Modal
      id="dlgPriestEducation"
      open
      onClose={onClose}
      title={row ? 'Edit Education' : 'Add Education'}
      footer={(
        <>
          <Button id="btnSaveEducation" variant="primary" startIcon={<Icon as={Save} />} onClick={() => { void submit() }}>Save</Button>
          <Button id="btnCancelEducation" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormSelect id="ddlEducationLevel" control={control} name="educationLevelId" label="Education Level" required placeholder="Select education level" options={toSelectOptions(levels)} />
        <Show when={needsProgram}>
          <FormSelect id="ddlEducationProgram" control={control} name="educationProgramId" label="Program" required placeholder="Select program" options={toProgramOptions(programs, levelId)} />
        </Show>
        <FormTextField id="txtEducationInstitution" control={control} name="institution" label="Institution" required autoFocus placeholder="Enter institution" maxLength={PRIEST_FIELD_LIMITS.institution} />
        <FormTextField id="txtEducationYear" control={control} name="yearOfPassing" label="Year of Passing" type="number" required placeholder="Enter year of passing" min={PRIEST_FIELD_LIMITS.earliestYear} max={todayIsoDate().slice(0, 4)} />
        <FormTextarea id="txtaEducationNotes" control={control} name="notes" label="Other Notes" placeholder="Enter other notes" rows={3} />
      </Stack>
    </Modal>
  )
}

export interface PriestEducationTabProps {
  /** The page title of the Pastor form, the title of its toasts. */
  pageTitle: string
  rows: readonly PriestEducationRow[]
  onChange: (rows: PriestEducationRow[]) => void
  levels: readonly PriestEducationLevelOption[]
  programs: readonly PriestEducationProgramOption[]
  canWrite: boolean
}

/**
 * The Education tab of the pastor form: the grid of education rows and the dialog that adds or edits one. The rows live in the form and are saved with the pastor; a program is asked
 * for only for a level that has programs (above level 3).
 */
export function PriestEducationTab({ rows, onChange, levels, programs, pageTitle, canWrite }: PriestEducationTabProps) {
  //#region States
  const [editing, setEditing] = useState<string | 'new' | null>(null)
  //#endregion

  //#region Handlers
  const handleSave = (values: EducationDialogValues) => {
    const level = levels.find((candidate) => idToText(candidate.id) === values.educationLevelId)
    const needsProgram = levelHasPrograms(levels, values.educationLevelId)
    const program = programs.find((candidate) => idToText(candidate.id) === values.educationProgramId)
    const key = editing !== null && editing !== 'new' ? editing : nextRowKey(rows)
    const saved: PriestEducationRow = {
      key,
      educationLevelId: values.educationLevelId,
      educationLevelName: level?.name ?? '',
      educationProgramId: needsProgram ? values.educationProgramId : '',
      educationProgramName: needsProgram ? program?.name ?? '' : '',
      institution: values.institution.trim(),
      yearOfPassing: values.yearOfPassing,
      notes: values.notes,
    }
    onChange(editing === 'new' ? [...rows, saved] : rows.map((candidate) => (candidate.key === key ? saved : candidate)))
    setEditing(null)
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<PriestEducationRow>[]>(() => [
    { id: 'educationLevelName', header: 'Education Level', accessorKey: 'educationLevelName' },
    { id: 'educationProgramName', header: 'Program', accessorFn: (education) => education.educationProgramName || '-' },
    { id: 'institution', header: 'Institution', accessorKey: 'institution' },
    { id: 'yearOfPassing', header: 'Year of Passing', accessorKey: 'yearOfPassing' },
    ...(canWrite
      ? [actionsColumn<PriestEducationRow>((education) => [
          { key: 'edit', id: 'menuItemEditEducation', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(education.key) } },
          { key: 'delete', id: 'menuItemDeleteEducation', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { onChange(rows.filter((candidate) => candidate.key !== education.key)) } },
        ])]
      : []),
  ], [canWrite, onChange, rows])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <FormSection level="secondary" id="sectionEducationRows" title="Education" actions={canWrite ? <Button size="sm" id="btnAddEducation" startIcon={<Icon as={Plus} />} onClick={() => { setEditing('new') }}>Add Education</Button> : undefined}>
        <DataTable level="tertiary" id="tblPriestEducation" columns={columns} data={[...rows]} getRowId={(education) => education.key} searchable={false} columnMenu={false} emptyTitle="No Education Added" />
      </FormSection>
      <Show when={editing !== null}>
        <EducationDialog row={editing === 'new' ? undefined : rows.find((candidate) => candidate.key === editing)} levels={levels} programs={programs} pageTitle={pageTitle} onSave={handleSave} onClose={() => { setEditing(null) }} />
      </Show>
    </Stack>
  )
  //#endregion
}
