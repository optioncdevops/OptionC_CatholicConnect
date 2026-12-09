import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useChangeHouseholdHead, useHouseholdHeadCandidates } from '../../hooks/useHouseholds'
import type { HouseholdHeadCandidate, HouseholdHeadChangeFormValues } from '../../types/Household.types'
import { toHouseholdHeadChangeInput } from '../../utils/householdUtils'
import { householdHeadChangeSchema } from '../../validators/Household.validator'

interface ChangeHouseholdHeadFormProps {
  householdId: number
  currentHeadId: number | null
  candidates: HouseholdHeadCandidate[]
  pageTitle: string
  onClose: () => void
}

/** The field of the dialog: the new head, an eligible member of a current family other than the current head. A refused change stays in the form. */
function ChangeHouseholdHeadForm({ householdId, currentHeadId, candidates, pageTitle, onClose }: ChangeHouseholdHeadFormProps) {
  //#region Hooks
  const change = useChangeHouseholdHead()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => householdHeadChangeSchema(), [])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<HouseholdHeadChangeFormValues>({ resolver: zodResolver(schema), defaultValues: { memberId: '' } })
  const memberOptions = useMemo(() => candidates.filter((member) => member.id !== currentHeadId).map((member) => ({ value: idToText(member.id), label: `${member.fullName} (${member.familyName}, ${member.relationshipName})` })), [candidates, currentHeadId])
  //#endregion

  //#region Handlers
  const onValid = async (values: HouseholdHeadChangeFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await change.mutateAsync(toHouseholdHeadChangeInput(householdId, values.memberId)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<HouseholdHeadChangeFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (memberOptions.length === 0) {
    return (
      <Alert tone="warning" title="No Eligible Member">
        No other member of the household's families can be the head: a head must be active, 18 or older, and have a relationship that allows it (for example Father, Mother or Legal Guardian).
      </Alert>
    )
  }

  return (
    <Form id="formChangeHouseholdHead" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormSelect control={control} id="ddlNewHouseholdHead" name="memberId" label="New Head Of Household" required clearable={false} placeholder="Select new head of household" options={memberOptions} hint="The family relationships do not change." />
      <FormRequiredNote id="txtChangeHouseholdHeadRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveHouseholdHead" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelHouseholdHead" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface ChangeHouseholdHeadDialogProps {
  /** The household whose head changes; undefined keeps the dialog closed. */
  householdId: number | undefined
  /** The current Head of Household, left out of the choices. */
  currentHeadId: number | null
  /** The household name shown under the title. */
  householdName: string
  pageTitle: string
  onClose: () => void
}

/** "Change Head Of Household": makes an eligible member of a current family the head (owner decision F17); the server checks the rule again. */
export function ChangeHouseholdHeadDialog({ householdId, currentHeadId, householdName, pageTitle, onClose }: ChangeHouseholdHeadDialogProps) {
  //#region Hooks
  const candidates = useHouseholdHeadCandidates({ householdId, familyIds: [] })
  //#endregion

  //#region Render
  return (
    <Modal id="dlgChangeHouseholdHead" open={householdId !== undefined} onClose={onClose} title="Change Head Of Household" description={householdName}>
      <Show when={candidates.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={candidates.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(candidates.error)}</Alert>
      </Show>
      {householdId !== undefined && candidates.data !== undefined && <ChangeHouseholdHeadForm key={householdId} householdId={householdId} currentHeadId={currentHeadId} candidates={candidates.data} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
  //#endregion
}
