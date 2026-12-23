import { useMemo } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSelect, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import type { FamilyMemberFormValues, FamilyOptions } from '../../types/Family.types'
import { emptyFamilyMember } from '../../utils/familyUtils'
import { FAMILY_MEMBER_FIELD_LIMITS, familyMemberSchema } from '../../validators/Family.validator'

/** The gender values of the API: 0 male, 1 female. */
const GENDER_OPTIONS = [{ value: '0', label: 'Male' }, { value: '1', label: 'Female' }]

/** The Hispanic values: empty means not stated. */
const HISPANIC_OPTIONS = [{ value: '1', label: 'Yes' }, { value: '0', label: 'No' }]

/** The marital status values of the API: 1 Single, 2 Married. */
const MARITAL_OPTIONS = [{ value: '1', label: 'Single' }, { value: '2', label: 'Married' }]

export interface FamilyMemberDialogProps {
  open: boolean
  /** The values of the row being edited; undefined for a new member. */
  initial?: FamilyMemberFormValues
  /** True when the parish types its ids (the Id field is then shown and required). */
  codeRequired: boolean
  /** True when another member of the new family is already the head. */
  headTaken: boolean
  /** The sign-in e-mails the other members already use (lower case). */
  usedLoginEmails: readonly string[]
  options: FamilyOptions
  pageTitle: string
  /** Called with the valid values; the page keeps the list and sends it with the family. */
  onSave: (values: FamilyMemberFormValues) => void
  onClose: () => void
}

/** "Add Member" / "Edit Member" of a new family (legacy dialog): the essential profile and the optional sign-in access; no API call, the family save sends the list. */
export function FamilyMemberDialog({ open, initial, codeRequired, headTaken, usedLoginEmails, options, pageTitle, onSave, onClose }: FamilyMemberDialogProps) {
  //#region Form
  const schema = useMemo(() => familyMemberSchema(codeRequired, headTaken, usedLoginEmails), [codeRequired, headTaken, usedLoginEmails])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<FamilyMemberFormValues>({
    resolver: zodResolver(schema),
    defaultValues: initial ?? emptyFamilyMember(),
  })
  const hasPortalAccess = useWatch({ control, name: 'hasPortalAccess' })
  //#endregion

  //#region Handlers
  const onValid = (values: FamilyMemberFormValues) => {
    onSave(values)
    onClose()
  }

  const onInvalid = (errors: FieldErrors<FamilyMemberFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  const today = todayIsoDate()

  return (
    <Modal id="dlgFamilyMember" open={open} onClose={onClose} title={initial ? 'Edit Member' : 'Add Member'} size="2xl">
      <Form id="formFamilyMember" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} errorTitle={pageTitle}>
        <FormRequiredNote id="txtFamilyMemberRequiredNote" placement="inline" />
        <FormGrid cols={4} compact>
          <Show when={codeRequired}>
            <FormTextField control={control} id="txtMemberCode" name="code" label="Code" required placeholder="Enter code" maxLength={FAMILY_MEMBER_FIELD_LIMITS.code} />
          </Show>
          <FormSelect control={control} id="ddlPrefix" name="prefixId" label="Prefix" placeholder="Select prefix" options={options.prefixes.map((item) => ({ value: idToText(item.id), label: item.name }))} />
          <FormTextField control={control} id="txtFirstName" name="firstName" label="First Name" required autoFocus={!codeRequired} placeholder="Enter first name" maxLength={FAMILY_MEMBER_FIELD_LIMITS.name} />
          <FormTextField control={control} id="txtMiddleName" name="middleName" label="Middle Name" placeholder="Enter middle name" maxLength={FAMILY_MEMBER_FIELD_LIMITS.name} />
          <FormTextField control={control} id="txtLastName" name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={FAMILY_MEMBER_FIELD_LIMITS.name} />
          <FormTextField control={control} id="dtpDateOfBirth" name="dateOfBirth" label="Date Of Birth" type="date" required placeholder="Select date of birth" max={today} />
          <FormSelect control={control} id="ddlGender" name="gender" label="Gender" required clearable={false} placeholder="Select gender" options={GENDER_OPTIONS} />
          <FormSelect control={control} id="ddlHispanic" name="isHispanic" label="Hispanic" placeholder="Select hispanic" options={HISPANIC_OPTIONS} />
          <FormSelect control={control} id="ddlEthnicity" name="ethnicityId" label="Ethnicity" required clearable={false} placeholder="Select ethnicity" options={options.ethnicities.map((item) => ({ value: idToText(item.id), label: item.name }))} />
          <FormSelect control={control} id="ddlRelationship" name="relationshipTypeId" label="Relationship" required clearable={false} placeholder="Select relationship" options={options.relationshipTypes.map((item) => ({ value: idToText(item.id), label: item.name }))} />
          <FormTextField control={control} id="txtMemberEmail" name="email" label="Email" type="email" placeholder="Enter email" maxLength={FAMILY_MEMBER_FIELD_LIMITS.email} autoComplete="off" />
          <FormTextField control={control} id="txtMobileNumber" name="mobile" label="Mobile Number" type="tel" required inputFormat="phone" placeholder="Enter mobile number" />
          <FormSelect control={control} id="ddlBloodGroup" name="bloodGroupId" label="Blood Group" placeholder="Select blood group" options={options.bloodGroups.map((item) => ({ value: idToText(item.id), label: item.code }))} />
          <FormSelect control={control} id="ddlMaritalStatus" name="maritalStatus" label="Marital Status" placeholder="Select marital status" options={MARITAL_OPTIONS} />
        </FormGrid>
        <FormGrid cols={2} compact>
          <FormCheckbox control={control} id="chkIsHead" name="isHead" label="Head Of The Family" hint="At most one member is the head; the first member becomes the head when none is chosen." />
          <FormCheckbox control={control} id="chkHasPortalAccess" name="hasPortalAccess" label="Portal Sign-In Access" hint="A sign-in account is created with the email and password below. Only a member aged 18 or above can sign in." />
        </FormGrid>
        <Show when={hasPortalAccess}>
          <FormGrid cols={4} compact>
            <FormTextField control={control} id="txtLoginEmail" name="loginEmail" label="Sign-In Email" type="email" required placeholder="Enter sign-in email" maxLength={FAMILY_MEMBER_FIELD_LIMITS.email} autoComplete="off" />
            <FormTextField control={control} id="txtPassword" name="password" label="Password" type="password" required placeholder="Enter password" maxLength={FAMILY_MEMBER_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
          </FormGrid>
        </Show>
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSaveFamilyMember" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelFamilyMember" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
