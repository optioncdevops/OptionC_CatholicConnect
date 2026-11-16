import { useCallback, useMemo } from 'react'
import { Check, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormNativeSelect, FormRequiredNote, FormSelect, FormTextField, FormTextarea } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { ReligiousEducationFormRow, ReligiousPersonOptions } from '../../types/ReligiousPerson.types'
import { emptyEducationRow } from '../../utils/religiousPersonUtils'
import { PROGRAM_REQUIRED_ABOVE_LEVEL, RELIGIOUS_FIELD_LIMITS, currentYear, educationRowSchema } from '../../validators/ReligiousPerson.validator'

export interface EducationDialogProps {
  open: boolean
  /** The row to edit; undefined for an add. */
  row?: ReligiousEducationFormRow
  options: ReligiousPersonOptions
  pageTitle: string
  onSave: (row: ReligiousEducationFormRow) => void
  onClose: () => void
}

/**
 * "Add Education" / "Edit Education" (legacy modal): the level, the program (shown and required above level 3, the programs of the level), the institution,
 * the year of passing and notes. The row is kept in the person form and saved with it.
 */
export function EducationDialog({ open, row, options, pageTitle, onSave, onClose }: EducationDialogProps) {
  //#region Form
  const schema = useMemo(() => educationRowSchema(), [])
  const { control, handleSubmit, setValue } = useForm<ReligiousEducationFormRow>({ resolver: zodResolver(schema), defaultValues: row ?? emptyEducationRow() })
  const [levelId, programId] = useWatch({ control, name: ['educationLevelId', 'educationProgramId'] })
  const programShown = (toPositiveInt(levelId) ?? 0) > PROGRAM_REQUIRED_ABOVE_LEVEL
  const programs = useMemo(() => options.programs.filter((program) => idToText(program.educationLevelId) === levelId), [options.programs, levelId])
  const clearProgram = useCallback(() => { setValue('educationProgramId', '') }, [setValue])
  //#endregion

  //#region Effects
  // A program that is not one of the chosen level (or a level without programs) is cleared.
  useClearStaleValue(!programShown || !programs.some((program) => idToText(program.id) === programId), programId !== '', clearProgram)
  //#endregion

  //#region Handlers
  const onValid = (values: ReligiousEducationFormRow) => {
    onSave({
      ...values,
      educationLevelName: options.educationLevels.find((level) => idToText(level.id) === values.educationLevelId)?.name ?? '',
      educationProgramName: programs.find((program) => idToText(program.id) === values.educationProgramId)?.name ?? '',
    })
  }

  const onInvalid = (errors: FieldErrors<ReligiousEducationFormRow>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgEducation" open={open} onClose={onClose} title={row ? 'Edit Education' : 'Add Education'}>
      <Form id="formEducation" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        <FormNativeSelect control={control} id="ddlEducationLevel" name="educationLevelId" label="Education Level" required autoFocus placeholder="Select education level" options={options.educationLevels.map((level) => ({ value: idToText(level.id), label: level.name }))} />
        <Show when={programShown}>
          <FormSelect control={control} id="ddlEducationProgram" name="educationProgramId" label="Program" required placeholder="Select program" options={programs.map((program) => ({ value: idToText(program.id), label: program.name }))} />
        </Show>
        <FormTextField control={control} id="txtEducationInstitution" name="institution" label="Institution" required placeholder="Enter institution" maxLength={RELIGIOUS_FIELD_LIMITS.institution} />
        <FormTextField control={control} id="txtYearOfPassing" name="yearOfPassing" label="Year Of Passing" type="number" required placeholder="Enter year of passing" min={RELIGIOUS_FIELD_LIMITS.earliestYear} max={currentYear()} />
        <FormTextarea control={control} id="txtaEducationNotes" name="notes" label="Other Notes" placeholder="Enter other notes" rows={3} maxLength={RELIGIOUS_FIELD_LIMITS.educationNotes} />
        <FormRequiredNote id="txtEducationRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Check} />} id="btnSaveEducation" type="submit" variant="primary">Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelEducation" variant="outline" onClick={onClose}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
