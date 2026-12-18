import { useMemo } from 'react'
import { Check, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import type { TrainingSessionFormRow } from '../../types/Training.types'
import { emptyTrainingSession } from '../../utils/trainingUtils'
import { TRAINING_FIELD_LIMITS, trainingSessionSchema } from '../../validators/Training.validator'

export interface TrainingSessionModalProps {
  open: boolean
  /** The session to edit; undefined for an add. */
  row?: TrainingSessionFormRow
  /** The event's other sessions: the session may not overlap any of them. */
  otherSessions: readonly TrainingSessionFormRow[]
  /** The registration start the event form holds (`yyyy-MM-dd`, `''` when not chosen): a session cannot start before it. */
  registrationStart: string
  pageTitle: string
  onSave: (row: TrainingSessionFormRow) => void
  onClose: () => void
}

/**
 * "Add Session" / "Edit Session" (a row of the legacy "Event Sessions" section): start and end time, credit hours, instructor and location.
 * The session is kept in the event form and saved with it.
 */
export function TrainingSessionModal({ open, row, otherSessions, registrationStart, pageTitle, onSave, onClose }: TrainingSessionModalProps) {
  //#region Form
  const schema = useMemo(() => trainingSessionSchema(registrationStart, otherSessions), [registrationStart, otherSessions])
  const { control, handleSubmit } = useForm<TrainingSessionFormRow>({ resolver: zodResolver(schema), defaultValues: row ?? emptyTrainingSession() })
  const startDateTime = useWatch({ control, name: 'startDateTime' })
  //#endregion

  //#region Handlers
  const onValid = (values: TrainingSessionFormRow) => {
    onSave({ ...values, sessionId: row?.sessionId ?? 0, creditHours: values.creditHours.trim(), instructor: values.instructor.trim(), location: values.location.trim() })
  }

  const onInvalid = (errors: FieldErrors<TrainingSessionFormRow>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgTrainingSession" open={open} onClose={onClose} title={row ? 'Edit Session' : 'Add Session'} size="lg">
      <Form id="formTrainingSession" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        <FormRequiredNote id="txtSessionRequiredNote" placement="inline" />
        <FormGrid cols={2}>
          <FormTextField control={control} id="dtpSessionStartTime" name="startDateTime" label="Start Time" type="datetime-local" required autoFocus placeholder="Select start time" />
          <FormTextField control={control} id="dtpSessionEndTime" name="endDateTime" label="End Time" type="datetime-local" required placeholder="Select end time" min={startDateTime || undefined} />
          <FormTextField control={control} id="txtSessionCreditHours" name="creditHours" label="Credit Hours" required inputMode="decimal" validationRule="decimalOnly" decimalPlaces={2} placeholder="Enter credit hours" maxLength={TRAINING_FIELD_LIMITS.creditHours} />
          <FormTextField control={control} id="txtSessionInstructor" name="instructor" label="Instructor" required placeholder="Enter instructor" maxLength={TRAINING_FIELD_LIMITS.instructor} />
          <FormTextField control={control} id="txtSessionLocation" name="location" label="Location" required placeholder="Enter location" maxLength={TRAINING_FIELD_LIMITS.location} />
        </FormGrid>
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Check} />} id="btnSaveSession" type="submit" variant="primary">Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelSession" variant="outline" onClick={onClose}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
