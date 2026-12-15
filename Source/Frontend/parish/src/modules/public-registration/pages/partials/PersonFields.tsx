import type { Control } from 'react-hook-form'
import { FormGrid, FormSelect, FormTextField } from '@app/components/formControls'
import { todayIsoDate } from '@app/utilities/dateFormat'
import type { PersonFormValues } from '../../types/PublicRegistration.types'
import { GENDER_OPTIONS, HISPANIC_OPTIONS, MARITAL_OPTIONS } from '../../utils/publicRegistrationUtils'
import { REGISTRATION_FIELD_LIMITS } from '../../validators/PublicRegistration.validator'

/** The select options of the person fields. */
export interface PersonFieldOptions {
  prefixes: { value: string; label: string }[]
  ethnicities: { value: string; label: string }[]
  relationships: { value: string; label: string }[]
  bloodGroups: { value: string; label: string }[]
  /** The parish's lists of the member registration (P62); each program keeps its study level as id text. */
  studyLevels: { value: string; label: string }[]
  programs: { value: string; label: string; studyLevelId: string }[]
  occupations: { value: string; label: string }[]
}

export interface PersonFieldsProps {
  control: Control<PersonFormValues>
  options: PersonFieldOptions
  /** True when the e-mail is required (a member registration). */
  emailRequired: boolean
  /** The columns of the fields: two in the Add Member dialog (the default), the page's three on the member registration page. */
  cols?: 2 | 3
}

/** The profile fields of one person (the Add Member dialog of the family form of phase 3, without the code and the sign-in access). */
export function PersonFields({ control, options, emailRequired, cols = 2 }: PersonFieldsProps) {
  const today = todayIsoDate()
  return (
    <FormGrid cols={cols}>
      <FormSelect control={control} id="ddlPrefix" name="prefixId" label="Prefix" placeholder="Select prefix" options={options.prefixes} />
      <FormTextField control={control} id="txtFirstName" name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={REGISTRATION_FIELD_LIMITS.name} />
      <FormTextField control={control} id="txtMiddleName" name="middleName" label="Middle Name" placeholder="Enter middle name" maxLength={REGISTRATION_FIELD_LIMITS.name} />
      <FormTextField control={control} id="txtLastName" name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={REGISTRATION_FIELD_LIMITS.name} />
      <FormTextField control={control} id="dtpDateOfBirth" name="dateOfBirth" label="Date Of Birth" type="date" required placeholder="Select date of birth" max={today} />
      <FormSelect control={control} id="ddlGender" name="gender" label="Gender" required clearable={false} placeholder="Select gender" options={GENDER_OPTIONS} />
      <FormSelect control={control} id="ddlHispanic" name="isHispanic" label="Hispanic" placeholder="Select hispanic" options={HISPANIC_OPTIONS} />
      <FormSelect control={control} id="ddlEthnicity" name="ethnicityId" label="Ethnicity" required clearable={false} placeholder="Select ethnicity" options={options.ethnicities} />
      <FormSelect control={control} id="ddlRelationship" name="relationshipTypeId" label="Relationship" required clearable={false} placeholder="Select relationship" options={options.relationships} />
      <FormTextField control={control} id="txtPersonEmail" name="email" label="Email" type="email" required={emailRequired} placeholder="Enter email" maxLength={REGISTRATION_FIELD_LIMITS.email} />
      <FormTextField control={control} id="txtMobileNumber" name="mobile" label="Mobile Number" type="tel" required inputFormat="phone" placeholder="Enter mobile number" />
      <FormSelect control={control} id="ddlBloodGroup" name="bloodGroupId" label="Blood Group" placeholder="Select blood group" options={options.bloodGroups} />
      <FormSelect control={control} id="ddlMaritalStatus" name="maritalStatus" label="Marital Status" placeholder="Select marital status" options={MARITAL_OPTIONS} />
    </FormGrid>
  )
}
