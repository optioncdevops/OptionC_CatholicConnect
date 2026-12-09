import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveSafeEnvironment, useUpdateSafeEnvironment } from '../../hooks/useStaffTracking'
import type { SafeEnvironmentFormValues, SafeEnvironmentRecord } from '../../types/StaffTracking.types'
import { BACKGROUND_CHECK_OPTIONS, toSafeEnvironmentFieldsInput, toSafeEnvironmentFormValues } from '../../utils/staffTrackingUtils'
import { STAFF_TRACKING_FIELD_LIMITS, safeEnvironmentSchema } from '../../validators/StaffTracking.validator'
import { TrackingCopyField } from './TrackingCopyField'

export interface SafeEnvironmentModalProps {
  open: boolean
  staffId: number
  /** The stored record; a record with no id is added. */
  record: SafeEnvironmentRecord | undefined
  pageTitle: string
  onClose: () => void
}

/** Add or edit the person's one safe-environment record: background check, training, renewal date, notes and an optional copy (IN5-2). */
export function SafeEnvironmentModal({ open, staffId, record, pageTitle, onClose }: SafeEnvironmentModalProps) {
  //#region Hooks
  const save = useSaveSafeEnvironment()
  const update = useUpdateSafeEnvironment()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [file, setFile] = useState<File>()
  const [removeFile, setRemoveFile] = useState(false)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<SafeEnvironmentFormValues>({ resolver: zodResolver(safeEnvironmentSchema(todayIsoDate())), values: toSafeEnvironmentFormValues(record) })
  //#endregion

  //#region Handlers
  const close = () => { setFormError(undefined); setFile(undefined); setRemoveFile(false); reset(); onClose() }

  const onValid = async (values: SafeEnvironmentFormValues) => {
    const fields = toSafeEnvironmentFieldsInput(values)
    setFormError(undefined)
    try {
      if (record?.id) notify.result(pageTitle, await update.mutateAsync({ ...fields, id: record.id, file, removeFile }))
      else notify.result(pageTitle, await save.mutateAsync({ ...fields, staffId, file }))
      close()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<SafeEnvironmentFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgSafeEnvironment" open={open} onClose={close} title={record?.id ? 'Edit Safe Environment' : 'Add Safe Environment'} size="lg">
      <Form id="formSafeEnvironment" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <FormGrid cols={2}>
          <FormTextField id="dtpBackgroundCheckOn" control={control} name="backgroundCheckOn" label="Background Check On" type="date" autoFocus placeholder="Select background check on" />
          <FormSelect id="ddlBackgroundCheckResult" control={control} name="backgroundCheckResult" label="Background Check Result" placeholder="Select background check result" searchable={false} options={BACKGROUND_CHECK_OPTIONS} />
          <FormTextField id="txtTrainingProgram" control={control} name="trainingProgram" label="Training Program" placeholder="Enter training program" maxLength={STAFF_TRACKING_FIELD_LIMITS.trainingProgram} />
          <FormTextField id="dtpTrainingCompletedOn" control={control} name="trainingCompletedOn" label="Training Completed On" type="date" placeholder="Select training completed on" />
          <FormTextField id="dtpRenewalDueOn" control={control} name="renewalDueOn" label="Renewal Due On" type="date" placeholder="Select renewal due on" />
          <FormSpan>
            <FormTextarea id="txtaSafeEnvironmentNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" rows={3} maxLength={STAFF_TRACKING_FIELD_LIMITS.notes} />
          </FormSpan>
        </FormGrid>
        <TrackingCopyField id="SafeEnvironmentCopy" storedName={record?.originalFileName} file={file} onFileChange={setFile} removeFile={removeFile} onRemoveFileChange={setRemoveFile} onReject={(message) => { notify.error(pageTitle, message) }} />
        <FormActions variant="inline">
          <Button id="btnSaveSafeEnvironment" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
          <Button id="btnCancelSafeEnvironment" variant="outline" startIcon={<Icon as={X} />} onClick={close} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
