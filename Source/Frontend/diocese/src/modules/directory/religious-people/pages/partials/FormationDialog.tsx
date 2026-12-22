import { useMemo } from 'react'
import { Check, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import type { ReligiousFormationFormRow, ReligiousPersonOptions } from '../../types/ReligiousPerson.types'
import { emptyFormationRow } from '../../utils/religiousPersonUtils'
import { RELIGIOUS_FIELD_LIMITS, formationRowSchema } from '../../validators/ReligiousPerson.validator'

export interface FormationDialogProps {
  open: boolean
  /** The row to edit; undefined for an add. */
  row?: ReligiousFormationFormRow
  options: ReligiousPersonOptions
  pageTitle: string
  onSave: (row: ReligiousFormationFormRow) => void
  onClose: () => void
}

/**
 * "Add Formation" / "Edit Formation" (legacy modal, legacy order): the institution, the stage (the stages of the page's type, from the API), the head of the institution, the
 * dates and the place. The row is kept in the person form and saved with it.
 */
export function FormationDialog({ open, row, options, pageTitle, onSave, onClose }: FormationDialogProps) {
  //#region Form
  const schema = useMemo(() => formationRowSchema(), [])
  const { control, handleSubmit } = useForm<ReligiousFormationFormRow>({ resolver: zodResolver(schema), defaultValues: row ?? emptyFormationRow() })
  //#endregion

  //#region Handlers
  const onValid = (values: ReligiousFormationFormRow) => {
    onSave({ ...values, formationStageName: options.formationStages.find((stage) => idToText(stage.id) === values.formationStageId)?.name ?? '' })
  }

  const onInvalid = (errors: FieldErrors<ReligiousFormationFormRow>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  const today = todayIsoDate()

  return (
    <Modal id="dlgFormation" open={open} onClose={onClose} title={row ? 'Edit Formation' : 'Add Formation'}>
      <Form id="formFormation" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        <FormRequiredNote id="txtFormationRequiredNote" placement="inline" />
        <FormTextField control={control} id="txtFormationInstitution" name="institution" label="Institution" required autoFocus placeholder="Enter institution" maxLength={RELIGIOUS_FIELD_LIMITS.institution} />
        <FormSelect control={control} id="ddlFormationStage" name="formationStageId" label="Stage" required placeholder="Select stage" options={options.formationStages.map((stage) => ({ value: idToText(stage.id), label: stage.name }))} />
        <FormTextField control={control} id="txtHeadOfInstitution" name="headOfInstitution" label="Head Of Institution" required placeholder="Enter head of institution" maxLength={RELIGIOUS_FIELD_LIMITS.headOfInstitution} />
        <FormTextField control={control} id="dtpFormationDateFrom" name="dateFrom" label="Date From" type="date" explainYearRange required placeholder="Select date from" max={today} />
        <FormTextField control={control} id="dtpFormationDateTo" name="dateTo" label="Date To" type="date" explainYearRange required placeholder="Select date to" max={today} />
        <FormTextField control={control} id="txtFormationPlace" name="place" label="Name Of The Place" placeholder="Enter name of the place" maxLength={RELIGIOUS_FIELD_LIMITS.formationPlace} />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Check} />} id="btnSaveFormation" type="submit" variant="primary">Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelFormation" variant="outline" onClick={onClose}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
