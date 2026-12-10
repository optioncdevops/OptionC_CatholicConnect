import { useMemo, useState } from 'react'
import { Check, RotateCcw, Undo2, X, XCircle } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextarea } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useDecideCertificate } from '../../hooks/useCertificateApprovals'
import type { CertificateApprovalRow, CertificateDecision, CertificateDecisionFormValues } from '../../types/CertificateApproval.types'
import { certificateDecisionTitle, toCertificateDecisionInput } from '../../utils/certificateApprovalUtils'
import { CERTIFICATE_APPROVAL_LIMITS, certificateDecisionSchema } from '../../validators/CertificateApproval.validator'

interface CertificateDecisionFormProps {
  item: CertificateApprovalRow
  decision: CertificateDecision
  pageTitle: string
  onClose: () => void
}

/** The field of the dialog: the note for the requester (optional on an approval) or the reason (required on a rejection and a reissue). A refusal stays in the form. */
function CertificateDecisionForm({ item, decision, pageTitle, onClose }: CertificateDecisionFormProps) {
  //#region Hooks
  const decide = useDecideCertificate()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const reasonRequired = decision !== 'approve'
  //#endregion

  //#region Form
  const schema = useMemo(() => certificateDecisionSchema(reasonRequired), [reasonRequired])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<CertificateDecisionFormValues>({ resolver: zodResolver(schema), defaultValues: { note: '' } })
  //#endregion

  //#region Handlers
  const onValid = async (values: CertificateDecisionFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await decide.mutateAsync({ decision, input: toCertificateDecisionInput(item.id, values.note) }))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<CertificateDecisionFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formCertificateDecision" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextarea control={control} id="txtaCertificateDecisionNote" name="note" label={reasonRequired ? 'Reason' : 'Note'} required={reasonRequired}
        placeholder={reasonRequired ? 'Enter reason' : 'Enter note'} rows={3} maxLength={CERTIFICATE_APPROVAL_LIMITS.note}
        hint={decision === 'reissue' ? 'The member may view the certificate once more; the reason is kept in the history.' : decision === 'return' ? 'The member corrects the request and resubmits it; the member is notified with this text.' : 'The member is notified with this text.'} />
      <FormRequiredNote id="txtCertificateDecisionRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={decision === 'approve' ? Check : decision === 'reject' ? XCircle : decision === 'return' ? Undo2 : RotateCcw} />} id="btnSaveCertificateDecision" type="submit" variant={decision === 'reject' ? 'danger' : 'primary'} loading={isSubmitting}>
          {decision === 'approve' ? 'Approve' : decision === 'reject' ? 'Reject' : decision === 'return' ? 'Return' : 'Reissue'}
        </Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelCertificateDecision" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface CertificateDecisionDialogProps {
  /** The certificate and the decision; null keeps the dialog closed. */
  target: { item: CertificateApprovalRow; decision: CertificateDecision } | null
  pageTitle: string
  onClose: () => void
}

/** "Approve / Reject / Return / Reissue Certificate": the decision of the issuing parish on one certificate; the API checks the status (and, for a reissue, the role) again. */
export function CertificateDecisionDialog({ target, pageTitle, onClose }: CertificateDecisionDialogProps) {
  return (
    <Modal id="dlgCertificateDecision" open={target !== null} onClose={onClose} title={target ? certificateDecisionTitle(target.decision) : ''}
      description={target ? `${target.item.code} · ${target.item.kindName} · ${target.item.memberName ?? '-'}` : undefined}>
      {target !== null && <CertificateDecisionForm key={`${String(target.item.id)}-${target.decision}`} item={target.item} decision={target.decision} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
}
