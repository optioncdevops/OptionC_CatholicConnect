import { useState } from 'react'
import { Ban, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote } from '@app/components/form'
import { FormTextarea } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSetChequeStatus } from '../../hooks/useDonations'
import type { Cheque, ChequeRejectFormValues } from '../../types/Donation.types'
import { DONATION_FIELD_LIMITS, chequeRejectSchema } from '../../validators/Donation.validator'

interface ChequeRejectModalProps {
  /** The cheque being rejected; `null` closes the dialog. */
  cheque: Cheque | null
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog; mounted only while the dialog is open, so every opening starts empty. */
function ChequeRejectForm({ cheque, pageTitle, onClose }: { cheque: Cheque; pageTitle: string; onClose: () => void }) {
  //#region Hooks
  const setStatus = useSetChequeStatus()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<ChequeRejectFormValues>({ resolver: zodResolver(chequeRejectSchema), defaultValues: { reason: '' } })
  //#endregion

  //#region Handlers
  const handleValid = async (values: ChequeRejectFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await setStatus.mutateAsync({ chequeId: cheque.chequeId, approve: false, reason: values.reason.trim() }))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ChequeRejectFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formChequeReject" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtChequeRejectRequiredNote" placement="inline" />
      <FormTextarea id="txtaRejectReason" control={control} name="reason" label="Reason" required autoFocus placeholder="Enter reason" maxLength={DONATION_FIELD_LIMITS.reason} showCount />
      <FormActions variant="inline">
        <Button id="btnRejectCheque" type="submit" variant="danger" startIcon={<Icon as={Ban} />} loading={isSubmitting}>Reject</Button>
        <Button id="btnCancelChequeReject" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** Check Reject Reason (legacy dialog of the Checks Cleared grid): the required reason (at most 500), then the cheque is rejected; the API's message as a toast. */
export function ChequeRejectModal({ cheque, pageTitle, onClose }: ChequeRejectModalProps) {
  return (
    <Modal id="dlgChequeReject" open={cheque !== null} onClose={onClose} title="Check Reject Reason" size="md">
      {cheque && <ChequeRejectForm cheque={cheque} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
}
