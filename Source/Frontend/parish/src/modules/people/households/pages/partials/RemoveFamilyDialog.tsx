import { useMemo, useState } from 'react'
import { Trash2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextarea } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useRemoveHouseholdFamily } from '../../hooks/useHouseholds'
import type { HouseholdFamily, HouseholdRemoveFormValues } from '../../types/Household.types'
import { toHouseholdFamilyRemoveInput } from '../../utils/householdUtils'
import { HOUSEHOLD_FIELD_LIMITS, householdRemoveSchema } from '../../validators/Household.validator'

interface RemoveFamilyFormProps {
  householdId: number
  family: HouseholdFamily
  pageTitle: string
  onClose: () => void
}

/** The field of the dialog: the reason, kept in the Association History. A refused removal (the family of the head) stays in the form with the API's message. */
function RemoveFamilyForm({ householdId, family, pageTitle, onClose }: RemoveFamilyFormProps) {
  //#region Hooks
  const removeFamily = useRemoveHouseholdFamily()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => householdRemoveSchema(), [])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<HouseholdRemoveFormValues>({ resolver: zodResolver(schema), defaultValues: { reason: '' } })
  //#endregion

  //#region Handlers
  const onValid = async (values: HouseholdRemoveFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await removeFamily.mutateAsync(toHouseholdFamilyRemoveInput(householdId, family.id, values.reason)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<HouseholdRemoveFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formRemoveFamily" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextarea control={control} id="txtaRemoveFamilyReason" name="reason" label="Reason" required placeholder="Enter reason" rows={3} maxLength={HOUSEHOLD_FIELD_LIMITS.removeReason} hint="The family itself is not changed; it only leaves this household." />
      <FormRequiredNote id="txtRemoveRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Trash2} />} id="btnSaveRemoveFamily" type="submit" variant="danger" loading={isSubmitting}>Remove</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelRemoveFamily" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface RemoveFamilyDialogProps {
  householdId: number
  /** The family that leaves; null keeps the dialog closed. */
  family: HouseholdFamily | null
  pageTitle: string
  onClose: () => void
}

/** "Remove Family Association": ends the family's association with the household, with the reason; the family of the Head of Household is refused by the server. */
export function RemoveFamilyDialog({ householdId, family, pageTitle, onClose }: RemoveFamilyDialogProps) {
  return (
    <Modal id="dlgRemoveFamily" open={family !== null} onClose={onClose} title="Remove Family Association" description={family?.name}>
      {family !== null && <RemoveFamilyForm key={family.id} householdId={householdId} family={family} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
}
