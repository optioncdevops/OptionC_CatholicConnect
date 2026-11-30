import { useState } from 'react'
import { X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormTextarea } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useRejectCongregationRequest } from '../../hooks/useCongregationRequests'
import type { RejectFormValues } from '../../types/CongregationRequest.types'
import { CONGREGATION_REQUEST_FIELD_LIMITS, rejectSchema } from '../../validators/CongregationRequest.validator'

/** The Reject dialog of the review page: one required note the diocese reads; closes only through Reject (after the call) or Cancel. */
export default function RejectRequestModal({ requestId, open, pageTitle, onClose, onRejected }: { requestId: number; open: boolean; pageTitle: string; onClose: () => void; onRejected: () => void }) {
  //#region Hooks
  const reject = useRejectCongregationRequest(requestId)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<RejectFormValues>({ resolver: zodResolver(rejectSchema), defaultValues: { reviewNote: '' } })
  //#endregion

  //#region Handlers
  const handleClose = () => {
    reset()
    setFormError(undefined)
    onClose()
  }

  const handleValid = async (values: RejectFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await reject.mutateAsync(values.reviewNote.trim()))
      handleClose()
      onRejected()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<RejectFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgRejectRequest" open={open} onClose={handleClose} title="Reject Request">
      <Form id="formRejectRequest" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle}>
        <FormTextarea id="txtaReviewNote" control={control} name="reviewNote" label="Note" required placeholder="Enter the reason the diocese will read" maxLength={CONGREGATION_REQUEST_FIELD_LIMITS.reviewNote} showCount />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={X} />} id="btnConfirmReject" type="submit" variant="danger" loading={isSubmitting}>Reject</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelReject" variant="outline" onClick={handleClose}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
