import { useMemo, useState } from 'react'
import { Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextarea, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useResubmitCertificateRequest } from '../../hooks/useCertificateRequests'
import type { CertificateItemRow, CertificateRequestFormValues } from '../../types/CertificateRequest.types'
import { toCertificateResubmitInput } from '../../utils/certificateRequestUtils'
import { CERTIFICATE_REQUEST_LIMITS, certificateRequestSchema } from '../../validators/CertificateRequest.validator'

interface ResubmitCertificateFormProps {
  item: CertificateItemRow
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: the parish's reason, then the corrected purpose and remarks of the request. A refused save stays in the form. */
function ResubmitCertificateForm({ item, pageTitle, onClose }: ResubmitCertificateFormProps) {
  //#region Hooks
  const resubmit = useResubmitCertificateRequest()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => certificateRequestSchema(), [])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<CertificateRequestFormValues>({ resolver: zodResolver(schema), defaultValues: { purpose: item.purpose, remarks: '' } })
  //#endregion

  //#region Handlers
  const onValid = async (values: CertificateRequestFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await resubmit.mutateAsync(toCertificateResubmitInput(item.id, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<CertificateRequestFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formResubmitCertificate" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Show when={item.decisionNote}>
        <Alert tone="info" title="Returned For Correction">{item.decisionNote}</Alert>
      </Show>
      <FormTextField control={control} id="txtResubmitCertificatePurpose" name="purpose" label="Purpose" required placeholder="Enter purpose" maxLength={CERTIFICATE_REQUEST_LIMITS.purpose} hint="The purpose and remarks belong to the whole request." autoFocus />
      <FormTextarea control={control} id="txtaResubmitCertificateRemarks" name="remarks" label="Remarks" placeholder="Enter remarks" rows={3} maxLength={CERTIFICATE_REQUEST_LIMITS.remarks} />
      <FormRequiredNote id="txtResubmitCertificateRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Send} />} id="btnSubmitResubmitCertificate" type="submit" variant="primary" loading={isSubmitting}>Resubmit</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelResubmitCertificate" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface ResubmitCertificateDialogProps {
  /** The certificate returned for correction; null keeps the dialog closed. */
  item: CertificateItemRow | null
  pageTitle: string
  onClose: () => void
}

/** "Correct And Resubmit": the member corrects the request the parish returned and sends the certificate back to it (script 859). */
export function ResubmitCertificateDialog({ item, pageTitle, onClose }: ResubmitCertificateDialogProps) {
  return (
    <Modal id="dlgResubmitCertificate" open={item !== null} onClose={onClose} title="Correct And Resubmit" description={item ? `${item.code} · ${item.kindName} · ${item.memberName ?? '-'}` : undefined}>
      {item !== null && <ResubmitCertificateForm key={item.id} item={item} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
}
