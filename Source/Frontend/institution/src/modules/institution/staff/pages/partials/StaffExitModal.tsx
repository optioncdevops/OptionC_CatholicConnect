import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useExitReasons, useSaveStaffExit, useUpdateStaffExit } from '../../hooks/useStaffTracking'
import type { StaffExitFormValues, StaffExitRecord } from '../../types/StaffTracking.types'
import { toExitFieldsInput, toExitFormValues, toExitReasonOptions } from '../../utils/staffTrackingUtils'
import { STAFF_TRACKING_FIELD_LIMITS, staffExitSchema } from '../../validators/StaffTracking.validator'

export interface StaffExitModalProps {
  open: boolean
  staffId: number
  /** The recorded exit to edit (reason, rehire, note); without an id a new exit is recorded. */
  record: StaffExitRecord | undefined
  pageTitle: string
  onClose: () => void
}

/**
 * Record or edit the exit of a person (IN5-5). Recording it ends every current role of the person here on Exit On and switches the login off, in one step on the server;
 * it is not undone (a person who comes back is added again on the Staff page). An edit changes the reason, the rehire flag and the note; the date is kept.
 */
export function StaffExitModal({ open, staffId, record, pageTitle, onClose }: StaffExitModalProps) {
  //#region Hooks
  const reasons = useExitReasons()
  const save = useSaveStaffExit()
  const update = useUpdateStaffExit()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const today = todayIsoDate()
  const isNew = !record?.id
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<StaffExitFormValues>({ resolver: zodResolver(staffExitSchema(today, isNew)), values: toExitFormValues(record?.id ? record : undefined, today) })
  const reasonOptions = useMemo(() => toExitReasonOptions(reasons.data ?? []), [reasons.data])
  //#endregion

  //#region Handlers
  const close = () => { setFormError(undefined); reset(); onClose() }

  const onValid = async (values: StaffExitFormValues) => {
    const fields = toExitFieldsInput(values)
    setFormError(undefined)
    try {
      if (record?.id) notify.result(pageTitle, await update.mutateAsync({ ...fields, id: record.id }))
      else notify.result(pageTitle, await save.mutateAsync({ ...fields, staffId, exitOn: values.exitOn }))
      close()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StaffExitFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgStaffExit"
      open={open}
      onClose={close}
      title={isNew ? 'Record Exit' : 'Edit Exit'}
      description={isNew ? 'Recording the exit ends every current role of this person here and switches the login off. It cannot be undone.' : undefined}
      size="lg"
    >
      <Form id="formStaffExit" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <FormGrid cols={2}>
          <Show when={isNew}>
            <FormTextField id="dtpExitOn" control={control} name="exitOn" label="Exit On" type="date" required autoFocus placeholder="Select exit on" />
          </Show>
          <FormSelect id="ddlExitReason" control={control} name="exitReasonId" label="Exit Reason" required placeholder="Select exit reason" searchable={false} options={reasonOptions} />
          <FormCheckbox id="chkEligibleToRehire" control={control} name="eligibleToRehire" label="Eligible To Rehire" fieldAligned />
          <FormSpan>
            <FormTextarea id="txtaExitNote" control={control} name="note" label="Note" placeholder="Enter note" rows={3} maxLength={STAFF_TRACKING_FIELD_LIMITS.note} />
          </FormSpan>
        </FormGrid>
        <FormRequiredNote id="txtExitRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button id="btnSaveStaffExit" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
          <Button id="btnCancelStaffExit" variant="outline" startIcon={<Icon as={X} />} onClick={close} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
