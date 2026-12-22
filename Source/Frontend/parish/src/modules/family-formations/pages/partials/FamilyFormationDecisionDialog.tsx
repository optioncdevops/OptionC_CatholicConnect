import { useMemo, useState } from 'react'
import { Check, X, XCircle } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { emptyToUndefined, idToText } from '@app/utilities/valueConvert'
import { useDecideFamilyFormation, useFamilyFormationDetails, useFamilyFormationHouseholds } from '../../hooks/useFamilyFormations'
import type { FamilyFormationDecisionFormValues, FamilyFormationDetail, FamilyFormationRow } from '../../types/FamilyFormation.types'
import { toFamilyFormationApprovalInput } from '../../utils/familyFormationUtils'
import { FAMILY_FORMATION_LIMITS, familyFormationDecisionSchema } from '../../validators/FamilyFormation.validator'

interface FamilyFormationDecisionFormProps {
  detail: FamilyFormationDetail
  approve: boolean
  pageTitle: string
  onClose: () => void
}

/**
 * The fields of the dialog: the note (optional on an approval) or the reason (required on a rejection); for the approval that completes the formation, the
 * new family's code when the parish uses manual codes and an optional household of the parish. A refusal stays in the form with the API's message.
 */
function FamilyFormationDecisionForm({ detail, approve, pageTitle, onClose }: FamilyFormationDecisionFormProps) {
  //#region Hooks
  const decide = useDecideFamilyFormation()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [householdSearch, setHouseholdSearch] = useState('')
  const completes = approve && detail.request.status === 2
  const leavingHeads = detail.members.filter((member) => member.isHeadOfPreviousFamily)
  //#endregion

  //#region Form
  const schema = useMemo(() => familyFormationDecisionSchema(!approve, completes && detail.request.needsFamilyCode), [approve, completes, detail.request.needsFamilyCode])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<FamilyFormationDecisionFormValues>({ resolver: zodResolver(schema), defaultValues: { note: '', newFamilyCode: '', householdId: '' } })
  const search = useDebounce(householdSearch, appConfig.searchDebounceMs)
  const households = useFamilyFormationHouseholds({ pageNumber: 1, pageSize: FAMILY_FORMATION_LIMITS.pickerPageSize, search: emptyToUndefined(search) }, completes)
  const householdOptions = useMemo(() => (households.data?.items ?? []).map((household) => ({ value: idToText(household.id), label: `${household.name} (${household.code})` })), [households.data])
  //#endregion

  //#region Handlers
  const onValid = async (values: FamilyFormationDecisionFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await decide.mutateAsync({ approve, input: toFamilyFormationApprovalInput(detail.request.id, values) }))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<FamilyFormationDecisionFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formFamilyFormationDecision" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Show when={completes}>
        <Alert tone="warning" title="The New Family Is Created Now">{`${detail.request.familyName} is created in this parish and ${detail.members.map((member) => member.fullName).join(' and ')} move into it with their sign-ins. Their children and other members stay where they are.`}</Alert>
      </Show>
      <Show when={completes && leavingHeads.length > 0}>
        <Alert tone="info" title="Head Of Family">{`${leavingHeads.map((member) => `${member.fullName} heads ${member.previousFamilyName}`).join('; ')}. If that family keeps other members, change its head first.`}</Alert>
      </Show>
      <Show when={completes && detail.request.needsFamilyCode}>
        <FormTextField control={control} id="txtFormationNewFamilyCode" name="newFamilyCode" label="Family Code" required placeholder="Enter family code" maxLength={FAMILY_FORMATION_LIMITS.familyCode} hint="This parish uses manual family codes." />
      </Show>
      <Show when={completes}>
        <FormSelect control={control} id="ddlFormationHousehold" name="householdId" label="Household" placeholder="Select household" options={householdOptions} loading={households.isFetching} onSearch={setHouseholdSearch} hint="An active household of this parish the new family joins." />
      </Show>
      <FormTextarea control={control} id="txtaFamilyFormationDecisionNote" name="note" label={approve ? 'Note' : 'Reason'} required={!approve} placeholder={approve ? 'Enter note' : 'Enter reason'} rows={3} maxLength={FAMILY_FORMATION_LIMITS.note}
        hint="The requesting parish is notified with this text." />
      <FormRequiredNote id="txtFamilyFormationDecisionRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={approve ? Check : XCircle} />} id="btnSaveFamilyFormationDecision" type="submit" variant={approve ? 'primary' : 'danger'} loading={isSubmitting}>{approve ? 'Approve' : 'Reject'}</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelFamilyFormationDecision" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface FamilyFormationDecisionDialogProps {
  /** The request and the decision; null keeps the dialog closed. */
  target: { item: FamilyFormationRow; approve: boolean } | null
  pageTitle: string
  onClose: () => void
}

/** "Approve / Reject Family Formation": the decision of the parish whose turn it is; the API checks the turn, the members and the head rule (F25) again. */
export function FamilyFormationDecisionDialog({ target, pageTitle, onClose }: FamilyFormationDecisionDialogProps) {
  //#region Hooks
  const details = useFamilyFormationDetails(target?.item.id)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgFamilyFormationDecision" open={target !== null} onClose={onClose} title={target?.approve ? 'Approve Family Formation' : 'Reject Family Formation'}
      description={target ? `${target.item.code} · ${target.item.familyName}` : undefined}>
      <Show when={details.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={details.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(details.error)}</Alert>
      </Show>
      {target !== null && details.data !== undefined && <FamilyFormationDecisionForm key={`${String(target.item.id)}-${String(target.approve)}`} detail={details.data} approve={target.approve} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
  //#endregion
}
