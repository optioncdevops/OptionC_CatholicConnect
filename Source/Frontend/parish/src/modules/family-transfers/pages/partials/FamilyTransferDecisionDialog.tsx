import { useMemo, useState } from 'react'
import { Check, Undo2, X, XCircle } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextarea } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useDecideFamilyTransfer } from '../../hooks/useFamilyTransfers'
import type { FamilyTransferDecision, FamilyTransferDecisionFormValues, FamilyTransferRow } from '../../types/FamilyTransfer.types'
import { familyTransferDecisionLabel, familyTransferDecisionTitle, toFamilyTransferDecisionInput } from '../../utils/familyTransferUtils'
import { FAMILY_TRANSFER_LIMITS, familyTransferDecisionSchema } from '../../validators/FamilyTransfer.validator'

interface FamilyTransferDecisionFormProps {
  item: FamilyTransferRow
  decision: FamilyTransferDecision
  pageTitle: string
  onClose: () => void
}

/** The field of the dialog: the note (optional on an approval and an acceptance) or the reason (required on a return and a rejection). A refusal stays in the form. */
function FamilyTransferDecisionForm({ item, decision, pageTitle, onClose }: FamilyTransferDecisionFormProps) {
  //#region Hooks
  const decide = useDecideFamilyTransfer()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const reasonRequired = decision === 'return' || decision === 'reject'
  //#endregion

  //#region Form
  const schema = useMemo(() => familyTransferDecisionSchema(reasonRequired), [reasonRequired])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<FamilyTransferDecisionFormValues>({ resolver: zodResolver(schema), defaultValues: { note: '' } })
  //#endregion

  //#region Handlers
  const onValid = async (values: FamilyTransferDecisionFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await decide.mutateAsync({ decision, input: toFamilyTransferDecisionInput(item.id, values.note) }))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<FamilyTransferDecisionFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formFamilyTransferDecision" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Show when={decision === 'accept'}>
        <Alert tone="warning" title="The Family Moves Now">The family, its active members and their sign-ins move to this parish today. Its mission parish and base community are cleared.</Alert>
      </Show>
      <FormTextarea control={control} id="txtaFamilyTransferDecisionNote" name="note" label={reasonRequired ? 'Reason' : 'Note'} required={reasonRequired}
        placeholder={reasonRequired ? 'Enter reason' : 'Enter note'} rows={3} maxLength={FAMILY_TRANSFER_LIMITS.note}
        hint={decision === 'return' ? 'The requester corrects the request and sends it again.' : 'The requester is notified with this text.'} />
      <FormRequiredNote id="txtFamilyTransferDecisionRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={decision === 'reject' ? XCircle : decision === 'return' ? Undo2 : Check} />} id="btnSaveFamilyTransferDecision" type="submit" variant={decision === 'reject' ? 'danger' : 'primary'} loading={isSubmitting}>
          {familyTransferDecisionLabel(decision)}
        </Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelFamilyTransferDecision" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface FamilyTransferDecisionDialogProps {
  /** The request and the decision; null keeps the dialog closed. */
  target: { item: FamilyTransferRow; decision: FamilyTransferDecision } | null
  pageTitle: string
  onClose: () => void
}

/** "Approve / Return / Reject / Accept Transfer": the decision of the parish whose turn it is; the API checks the parish and the status again. */
export function FamilyTransferDecisionDialog({ target, pageTitle, onClose }: FamilyTransferDecisionDialogProps) {
  return (
    <Modal id="dlgFamilyTransferDecision" open={target !== null} onClose={onClose} title={target ? familyTransferDecisionTitle(target.decision) : ''}
      description={target ? `${target.item.code} · ${target.item.familyName} · ${target.item.fromParishName} → ${target.item.toParishName}` : undefined}>
      {target !== null && <FamilyTransferDecisionForm key={`${String(target.item.id)}-${target.decision}`} item={target.item} decision={target.decision} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
}
