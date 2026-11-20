import { useMemo, useState } from 'react'
import { Check, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextarea } from '@app/components/formControls'
import { Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useApproveSacramentRequest, useRejectSacramentRequest } from '../../hooks/useSacramentRequests'
import type { SacramentRequestDecisionFormValues, SacramentRequestRow } from '../../types/Registration.types'
import { registerLabel, requestForLabel, toSacramentDecisionInput } from '../../utils/registrationUtils'
import { SACRAMENT_REQUEST_FIELD_LIMITS, sacramentDecisionSchema } from '../../validators/Registration.validator'

/** Approve or reject. */
export type SacramentDecision = 'approve' | 'reject'

interface DecisionFormProps {
  request: SacramentRequestRow
  decision: SacramentDecision
  pageTitle: string
  onClose: () => void
}

/** The note of the decision (optional for an approval, the required reason of a rejection). A refused decision stays in the form. */
function DecisionForm({ request, decision, pageTitle, onClose }: DecisionFormProps) {
  //#region Hooks
  const approve = useApproveSacramentRequest()
  const reject = useRejectSacramentRequest()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const isReject = decision === 'reject'
  const schema = useMemo(() => sacramentDecisionSchema(isReject), [isReject])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<SacramentRequestDecisionFormValues>({ resolver: zodResolver(schema), defaultValues: { note: '' } })
  //#endregion

  //#region Handlers
  const onValid = async (values: SacramentRequestDecisionFormValues) => {
    setFormError(undefined)
    try {
      const input = toSacramentDecisionInput(request.id, values)
      notify.result(pageTitle, isReject ? await reject.mutateAsync(input) : await approve.mutateAsync(input))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<SacramentRequestDecisionFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formSacramentDecision" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Stack gap={1}>
        <Text weight="semibold">{`${requestForLabel(request.requestFor)} Of ${registerLabel(request.kind)} ${request.entryCode ?? ''}`}</Text>
        <Text tone="muted">{request.personName ?? ''}</Text>
        <Text>{request.reason}</Text>
      </Stack>
      <FormTextarea
        control={control}
        id="txtaDecisionNote"
        name="note"
        label={isReject ? 'Reason' : 'Note'}
        required={isReject}
        placeholder={isReject ? 'Enter reason' : 'Enter note'}
        hint="The requester receives it in a notification."
        rows={4}
        maxLength={SACRAMENT_REQUEST_FIELD_LIMITS.note}
      />
      <FormRequiredNote id="txtDecisionRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button
          startIcon={<Icon as={Check} />}
          id={isReject ? 'btnRejectSacramentRequest' : 'btnApproveSacramentRequest'}
          type="submit"
          variant={isReject ? 'danger' : 'primary'}
          loading={isSubmitting}
        >
          {isReject ? 'Reject' : 'Approve'}
        </Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelSacramentDecision" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface SacramentDecisionDialogProps {
  /** The request to decide; null closes the dialog. */
  request: SacramentRequestRow | null
  decision: SacramentDecision
  pageTitle: string
  onClose: () => void
}

/** "Approve Request" / "Reject Request" of the Sacramental Requests grid: the request, and the note sent to the requester. */
export function SacramentDecisionDialog({ request, decision, pageTitle, onClose }: SacramentDecisionDialogProps) {
  return (
    <Modal id="dlgSacramentDecision" open={request !== null} onClose={onClose} title={decision === 'reject' ? 'Reject Request' : 'Approve Request'}>
      {request && <DecisionForm key={`${decision}-${String(request.id)}`} request={request} decision={decision} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
}
