import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useAssociateHouseholdFamily, useHouseholdFamilyChoices } from '../../hooks/useHouseholds'
import type { HouseholdAssociateFormValues } from '../../types/Household.types'
import { HOUSEHOLD_FAMILY_SEARCH_PAGE_SIZE, householdAssociateSchema } from '../../validators/Household.validator'

interface AssociateFamilyFormProps {
  householdId: number
  pageTitle: string
  onClose: () => void
}

/** The field of the dialog: a family searched on the server among the live, active families of the parish that are in no household. A refused save stays in the form. */
function AssociateFamilyForm({ householdId, pageTitle, onClose }: AssociateFamilyFormProps) {
  //#region Hooks
  const associate = useAssociateHouseholdFamily()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [searchText, setSearchText] = useState('')
  //#endregion

  //#region Form
  const schema = useMemo(() => householdAssociateSchema(), [])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<HouseholdAssociateFormValues>({ resolver: zodResolver(schema), defaultValues: { familyId: '' } })
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  const choices = useHouseholdFamilyChoices({ pageNumber: 1, pageSize: HOUSEHOLD_FAMILY_SEARCH_PAGE_SIZE, search: emptyToUndefined(search) })
  const familyOptions = useMemo(() => (choices.data?.items ?? []).map((family) => ({ value: idToText(family.id), label: `${family.name} (${family.code})` })), [choices.data])
  //#endregion

  //#region Handlers
  const onValid = async (values: HouseholdAssociateFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await associate.mutateAsync({ householdId, familyId: toPositiveInt(values.familyId) ?? 0 }))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<HouseholdAssociateFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formAssociateFamily" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormSelect control={control} id="ddlAssociateFamily" name="familyId" label="Family" required placeholder="Select family" options={familyOptions} loading={choices.isFetching} onSearch={setSearchText} hint="Search by reference, name or head; only active families that belong to no household are listed." />
      <FormRequiredNote id="txtAssociateRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveAssociateFamily" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelAssociateFamily" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface AssociateFamilyDialogProps {
  /** The household the family joins; undefined keeps the dialog closed. */
  householdId: number | undefined
  /** The household name shown under the title. */
  householdName: string
  pageTitle: string
  onClose: () => void
}

/** "Associate Family": adds a free family of the parish to the household; the server checks again that it is free and that the household is active. */
export function AssociateFamilyDialog({ householdId, householdName, pageTitle, onClose }: AssociateFamilyDialogProps) {
  return (
    <Modal id="dlgAssociateFamily" open={householdId !== undefined} onClose={onClose} title="Associate Family" description={householdName}>
      {householdId !== undefined && <AssociateFamilyForm key={householdId} householdId={householdId} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
}
