import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextField, FormTextarea } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useChangeFamilyHead, useFamilyHeadCandidates } from '../../hooks/useFamilies'
import type { FamilyHeadCandidate, FamilyHeadChangeFormValues } from '../../types/Family.types'
import { emptyFamilyHeadChange, toFamilyHeadChangeInput } from '../../utils/familyUtils'
import { FAMILY_HEAD_FIELD_LIMITS, familyHeadChangeSchema } from '../../validators/Family.validator'

interface ChangeFamilyHeadFormProps {
  familyId: number
  candidates: FamilyHeadCandidate[]
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: the new head (an eligible member other than the current head), the effective date and the reason. A refused change stays in the form. */
function ChangeFamilyHeadForm({ familyId, candidates, pageTitle, onClose }: ChangeFamilyHeadFormProps) {
  //#region Hooks
  const change = useChangeFamilyHead()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const today = todayIsoDate()
  const schema = useMemo(() => familyHeadChangeSchema(), [])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<FamilyHeadChangeFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyFamilyHeadChange(today),
  })
  const memberOptions = useMemo(() => candidates.filter((candidate) => !candidate.isHead).map((candidate) => ({ value: idToText(candidate.id), label: `${candidate.fullName} (${candidate.relationshipName})` })), [candidates])
  //#endregion

  //#region Handlers
  const onValid = async (values: FamilyHeadChangeFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await change.mutateAsync(toFamilyHeadChangeInput(familyId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<FamilyHeadChangeFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (memberOptions.length === 0) {
    return (
      <Alert tone="warning" title="No Eligible Member">
        No other member of this family can be the head: a head must be active, 18 or older, and have a relationship that allows it (for example Father, Mother or Legal Guardian). Update the members first.
      </Alert>
    )
  }

  return (
    <Form id="formChangeFamilyHead" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormSelect control={control} id="ddlNewFamilyHead" name="memberId" label="New Head Of Family" required clearable={false} placeholder="Select new head of family" options={memberOptions} />
      <FormTextField control={control} id="dtpHeadEffectiveOn" name="effectiveOn" label="Effective Date" type="date" required placeholder="Select effective date" max={today} />
      <FormTextarea control={control} id="txtaHeadChangeReason" name="reason" label="Reason" required placeholder="Enter reason" rows={3} maxLength={FAMILY_HEAD_FIELD_LIMITS.reason} />
      <FormRequiredNote id="txtChangeHeadRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveFamilyHead" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelFamilyHead" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface ChangeFamilyHeadDialogProps {
  /** The family whose head changes; undefined keeps the dialog closed. */
  familyId: number | undefined
  /** The family name shown under the title. */
  familyName: string
  pageTitle: string
  onClose: () => void
}

/** "Change Head Of Family": makes an eligible member the head, with the effective date and the reason; the server checks the eligibility again and records the history. */
export function ChangeFamilyHeadDialog({ familyId, familyName, pageTitle, onClose }: ChangeFamilyHeadDialogProps) {
  //#region Hooks
  const candidates = useFamilyHeadCandidates(familyId)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgChangeFamilyHead" open={familyId !== undefined} onClose={onClose} title="Change Head Of Family" description={familyName}>
      <Show when={candidates.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={candidates.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(candidates.error)}</Alert>
      </Show>
      {familyId !== undefined && candidates.data !== undefined && <ChangeFamilyHeadForm key={familyId} familyId={familyId} candidates={candidates.data} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
  //#endregion
}
