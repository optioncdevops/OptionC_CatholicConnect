import { useState } from 'react'
import { Check, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField, FormTextarea } from '@app/components/formControls'
import { Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useApproveMassRequest, useRejectMassRequest } from '../../hooks/useMassRequests'
import type { MassRequestApproveFormValues, MassRequestRejectFormValues, MassRequestRow } from '../../types/MassRequest.types'
import { toMassRequestApproveInput, toMassRequestRejectInput } from '../../utils/massRequestUtils'
import { MASS_REQUEST_FIELD_LIMITS, massRequestApproveSchema, massRequestRejectSchema } from '../../validators/MassRequest.validator'

/** Approve or reject. */
export type MassRequestDecision = 'approve' | 'reject'

interface DecisionFormProps {
  request: MassRequestRow
  pageTitle: string
  onClose: () => void
}

/** What the request is about: the requester, the intention and the dates. */
function RequestSummary({ request }: { request: MassRequestRow }) {
  return (
    <Stack gap={1}>
      <Text weight="semibold">{request.requesterName}</Text>
      <Text tone="muted">{`${request.intention} - ${formatDate(request.firstChoiceDate)}${request.secondChoiceDate ? ` / ${formatDate(request.secondChoiceDate)}` : ''} - ${request.churchName}`}</Text>
    </Stack>
  )
}

/** The amount recorded with the approval (no payment is taken, as in the legacy). A refused approval stays in the form. */
function ApproveForm({ request, pageTitle, onClose }: DecisionFormProps) {
  //#region Hooks
  const approve = useApproveMassRequest()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<MassRequestApproveFormValues>({ resolver: zodResolver(massRequestApproveSchema), defaultValues: { paymentAmount: '' } })
  //#endregion

  //#region Handlers
  const onValid = async (values: MassRequestApproveFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await approve.mutateAsync(toMassRequestApproveInput(request.id, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<MassRequestApproveFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formApproveMassRequest" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <RequestSummary request={request} />
      <FormTextField control={control} id="txtPaymentAmount" name="paymentAmount" label="Amount" type="number" inputMode="decimal" required autoFocus placeholder="Enter amount" step="0.01" />
      <FormRequiredNote id="txtApproveRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Check} />} id="btnApproveMassRequest" type="submit" variant="primary" loading={isSubmitting}>Approve</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelApproveMassRequest" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** The required reason of the rejection. A refused rejection stays in the form. */
function RejectForm({ request, pageTitle, onClose }: DecisionFormProps) {
  //#region Hooks
  const reject = useRejectMassRequest()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<MassRequestRejectFormValues>({ resolver: zodResolver(massRequestRejectSchema), defaultValues: { reason: '' } })
  //#endregion

  //#region Handlers
  const onValid = async (values: MassRequestRejectFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await reject.mutateAsync(toMassRequestRejectInput(request.id, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<MassRequestRejectFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formRejectMassRequest" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <RequestSummary request={request} />
      <FormTextarea control={control} id="txtaRejectReason" name="reason" label="Reason For Rejection" required placeholder="Enter reason for rejection" rows={4} maxLength={MASS_REQUEST_FIELD_LIMITS.reason} />
      <FormRequiredNote id="txtRejectRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Check} />} id="btnRejectMassRequest" type="submit" variant="danger" loading={isSubmitting}>Reject</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelRejectMassRequest" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface MassRequestDecisionDialogProps {
  /** The request to decide; null closes the dialog. */
  request: MassRequestRow | null
  decision: MassRequestDecision
  pageTitle: string
  onClose: () => void
}

/** "Mass Request Approval" (with the amount) / "Reason For Rejection" of the Mass Requests list (the legacy dialogs of New Registrations). */
export function MassRequestDecisionDialog({ request, decision, pageTitle, onClose }: MassRequestDecisionDialogProps) {
  return (
    <Modal id="dlgMassRequestDecision" open={request !== null} onClose={onClose} title={decision === 'reject' ? 'Reason For Rejection' : 'Mass Request Approval'}>
      {request && (decision === 'reject'
        ? <RejectForm key={`reject-${String(request.id)}`} request={request} pageTitle={pageTitle} onClose={onClose} />
        : <ApproveForm key={`approve-${String(request.id)}`} request={request} pageTitle={pageTitle} onClose={onClose} />)}
    </Modal>
  )
}
