import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSelect, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAddFamilyMemberRequest, useFamilyMemberRequestOptions } from '../../hooks/useFamilyProfile'
import type { FamilyMemberRequestFormValues, FamilyMemberRequestOptions } from '../../types/FamilyProfile.types'
import { GENDER_OPTIONS, HISPANIC_OPTIONS, MARITAL_OPTIONS, emptyFamilyMemberRequest, familyMemberRequestOptions, toFamilyMemberRequestInput } from '../../utils/familyProfileUtils'
import { FAMILY_MEMBER_REQUEST_FIELD_LIMITS, familyMemberRequestSchema } from '../../validators/FamilyProfile.validator'

interface AddFamilyMemberFormProps {
  options: FamilyMemberRequestOptions
  pageTitle: string
  onClose: () => void
}

/** The Add Family Member form: the profile of the person (the Add Member fields of the family form). A refused request stays in the form. */
function AddFamilyMemberForm({ options, pageTitle, onClose }: AddFamilyMemberFormProps) {
  //#region Hooks
  const add = useAddFamilyMemberRequest()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => familyMemberRequestSchema(), [])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<FamilyMemberRequestFormValues>({ resolver: zodResolver(schema), defaultValues: emptyFamilyMemberRequest() })
  const selects = useMemo(() => familyMemberRequestOptions(options), [options])
  const today = todayIsoDate()
  //#endregion

  //#region Handlers
  const handleValid = async (values: FamilyMemberRequestFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await add.mutateAsync(toFamilyMemberRequestInput(values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<FamilyMemberRequestFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formAddFamilyMember" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
      <Alert tone="info" title="Request To The Parish">The parish office reviews the request on its New Registrations page. Once it is approved, the person becomes a member of your family.</Alert>
      <FormRequiredNote id="txtAddFamilyMemberRequiredNote" placement="inline" />
      <FormGrid cols={2}>
        <FormSelect control={control} id="ddlRequestPrefix" name="prefixId" label="Prefix" placeholder="Select prefix" options={selects.prefixes} />
        <FormTextField control={control} id="txtRequestFirstName" name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={FAMILY_MEMBER_REQUEST_FIELD_LIMITS.name} />
        <FormTextField control={control} id="txtRequestMiddleName" name="middleName" label="Middle Name" placeholder="Enter middle name" maxLength={FAMILY_MEMBER_REQUEST_FIELD_LIMITS.name} />
        <FormTextField control={control} id="txtRequestLastName" name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={FAMILY_MEMBER_REQUEST_FIELD_LIMITS.name} />
        <FormTextField control={control} id="dtpRequestDateOfBirth" name="dateOfBirth" label="Date Of Birth" type="date" required placeholder="Select date of birth" max={today} />
        <FormSelect control={control} id="ddlRequestGender" name="gender" label="Gender" required clearable={false} placeholder="Select gender" options={GENDER_OPTIONS} />
        <FormSelect control={control} id="ddlRequestHispanic" name="isHispanic" label="Hispanic" placeholder="Select hispanic" options={HISPANIC_OPTIONS} />
        <FormSelect control={control} id="ddlRequestEthnicity" name="ethnicityId" label="Ethnicity" required clearable={false} placeholder="Select ethnicity" options={selects.ethnicities} />
        <FormSelect control={control} id="ddlRequestRelationship" name="relationshipTypeId" label="Relationship" required clearable={false} placeholder="Select relationship" options={selects.relationships} />
        <FormTextField control={control} id="txtRequestEmail" name="email" label="Email" type="email" placeholder="Enter email" maxLength={FAMILY_MEMBER_REQUEST_FIELD_LIMITS.email} autoComplete="off" />
        <FormTextField control={control} id="txtRequestMobile" name="mobile" label="Mobile Number" type="tel" required inputFormat="phone" placeholder="Enter mobile number" />
        <FormSelect control={control} id="ddlRequestBloodGroup" name="bloodGroupId" label="Blood Group" placeholder="Select blood group" options={selects.bloodGroups} />
        <FormSelect control={control} id="ddlRequestMaritalStatus" name="maritalStatus" label="Marital Status" placeholder="Select marital status" options={MARITAL_OPTIONS} />
      </FormGrid>
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveFamilyMemberRequest" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelFamilyMemberRequest" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface AddFamilyMemberModalProps {
  open: boolean
  pageTitle: string
  onClose: () => void
}

/**
 * "Add Family Member" of the Family Profile (script 908): the Head of Family's request for a new member of the family. It is sent to the parish's New
 * Registrations page (Member Requests, source Application); the lists are read when the dialog opens.
 */
export function AddFamilyMemberModal({ open, pageTitle, onClose }: AddFamilyMemberModalProps) {
  //#region Hooks
  const options = useFamilyMemberRequestOptions(open)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgAddFamilyMember" open={open} onClose={onClose} title="Add Family Member" size="lg">
      <Show when={options.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={options.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(options.error)}</Alert>
      </Show>
      <Show when={options.data}>
        {options.data && <AddFamilyMemberForm options={options.data} pageTitle={pageTitle} onClose={onClose} />}
      </Show>
    </Modal>
  )
  //#endregion
}
