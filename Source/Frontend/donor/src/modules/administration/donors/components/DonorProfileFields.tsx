import type { ReactNode } from 'react'
import type { Control } from 'react-hook-form'
import { BookUser, Mail, MapPin, UserCog, UserRound } from '@app/components/icons/fontAwesome'
import { Icon } from '@app/components/ui'
import { useWatch } from 'react-hook-form'
import { FormGrid, FormSection } from '@app/components/form'
import { FormPanel, FormPanelSection } from '@app/components/form/FormPanel'
import { FormCheckbox, FormPhoneField, FormRadioGroup, FormSelect, FormTextField, FormTextarea, type Option } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import type { DonorFormValues } from '../types/Donor.types'
import { GENDER_OPTIONS } from '../utils/donorUtils'
import { DONOR_FIELD_LIMITS, latestDateOfBirth } from '../validators/Donor.validator'

interface DonorProfileFieldsProps {
  control: Control<DonorFormValues>
  stateOptions: Option[]
  countryOptions: Option[]
  /** Today (`yyyy-MM-dd`): the Date Of Birth picker stops the day before. */
  today: string
  /** The separate Account section for screens using the standard standalone sections. */
  account?: ReactNode
  /** The account fields as content, used when Add/Edit Donor places every section in one page panel. */
  accountContent?: ReactNode
  singlePanel?: boolean
  /** With `singlePanel`: sections of the page after Background in the same panel (`FormPanelSection`; My Profile: My History, owner request 2026-12-07). */
  extraSections?: ReactNode
  /** The last part of the last panel: the Save and Cancel bar of the page (rule F-21). */
  footer?: ReactNode
}

function DonorProfileSection({ singlePanel, id, title, icon, actions, children }: { singlePanel: boolean; id: string; title: string; icon: ReactNode; actions?: ReactNode; children: ReactNode }) {
  return singlePanel
    ? <FormPanelSection id={id} title={title} icon={icon} actions={actions}>{children}</FormPanelSection>
    : <FormSection id={id} title={title} icon={icon} actions={actions}>{children}</FormSection>
}

/**
 * The profile sections of Add Donor, Edit Donor and My Profile (legacy `donor-add` / `donor-profile`): personal details, physical and mailing
 * address (Address 1 and Address 2 on one row, then City, State, Zip Code and Country on the next; every panel on its own row, owner 2026-12-03; the mailing fields hide
 * with Same As Physical Address and the server copies the physical address) and the background fields. The
 * e-mail, password and photo are placed by the page, because they differ between the screens.
 */
export function DonorProfileFields({ control, stateOptions, countryOptions, today, account, accountContent, singlePanel = false, extraSections, footer }: DonorProfileFieldsProps) {
  const sameAsPhysical = useWatch({ control, name: 'sameAsPhysicalAddress' })
  const sections = (
    <>
      <DonorProfileSection singlePanel={singlePanel} id="sectionPersonalDetails" icon={<Icon as={UserRound} />} title="Personal Details">
        <FormGrid>
          <FormTextField id="txtFirstName" control={control} name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={DONOR_FIELD_LIMITS.firstName} />
          <FormTextField id="txtLastName" control={control} name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={DONOR_FIELD_LIMITS.lastName} />
          <FormRadioGroup id="rdoGender" control={control} name="gender" legend="Gender" inline options={[...GENDER_OPTIONS]} />
          <FormTextField id="dtpDateOfBirth" control={control} name="dateOfBirth" label="Date Of Birth" type="date" placeholder="Select date of birth" max={latestDateOfBirth(today)} />
          <FormPhoneField id="txtPhoneNumber" control={control} name="phoneNumber" label="Phone Number" required placeholder="(###) ###-####" />
          <FormPhoneField id="txtHomeNumber" control={control} name="homeNumber" label="Home Number" placeholder="(###) ###-####" />
          <FormPhoneField id="txtWorkNumber" control={control} name="workNumber" label="Work Number" placeholder="(###) ###-####" />
        </FormGrid>
      </DonorProfileSection>
      {singlePanel && accountContent
        ? <FormPanelSection id="sectionAccount" icon={<Icon as={UserCog} />} title="Account">{accountContent}</FormPanelSection>
        : account}

      <DonorProfileSection singlePanel={singlePanel} id="sectionPhysicalAddress" icon={<Icon as={MapPin} />} title="Physical Address">
        <FormGrid cols={2}>
          <FormTextField id="txtPhysicalAddress1" control={control} name="physicalAddress1" label="Address 1" placeholder="Enter address line 1" maxLength={DONOR_FIELD_LIMITS.address} />
          <FormTextField id="txtPhysicalAddress2" control={control} name="physicalAddress2" label="Address 2" placeholder="Enter address line 2" maxLength={DONOR_FIELD_LIMITS.address} />
        </FormGrid>
        <FormGrid cols={4}>
          <FormTextField id="txtPhysicalCity" control={control} name="physicalCity" label="City" placeholder="Enter city" maxLength={DONOR_FIELD_LIMITS.city} />
          <FormSelect id="ddlPhysicalState" control={control} name="physicalState" label="State" placeholder="Select state" options={stateOptions} />
          <FormTextField id="txtPhysicalZipCode" control={control} name="physicalZipCode" label="Zip Code" placeholder="Enter zip code" inputFormat="zip" />
          <FormSelect id="ddlPhysicalCountry" control={control} name="physicalCountry" label="Country" placeholder="Select country" options={countryOptions} />
        </FormGrid>
      </DonorProfileSection>
      <DonorProfileSection singlePanel={singlePanel} id="sectionMailingAddress" icon={<Icon as={Mail} />} title="Mailing Address" actions={<FormCheckbox id="chkSameAsPhysicalAddress" control={control} name="sameAsPhysicalAddress" label="Same As Physical Address" />}>
        <Show when={!sameAsPhysical}>
          <FormGrid cols={2}>
            <FormTextField id="txtMailingAddress1" control={control} name="mailingAddress1" label="Address 1" placeholder="Enter address line 1" maxLength={DONOR_FIELD_LIMITS.address} />
            <FormTextField id="txtMailingAddress2" control={control} name="mailingAddress2" label="Address 2" placeholder="Enter address line 2" maxLength={DONOR_FIELD_LIMITS.address} />
          </FormGrid>
          <FormGrid cols={4}>
            <FormTextField id="txtMailingCity" control={control} name="mailingCity" label="City" placeholder="Enter city" maxLength={DONOR_FIELD_LIMITS.city} />
            <FormSelect id="ddlMailingState" control={control} name="mailingState" label="State" placeholder="Select state" options={stateOptions} />
            <FormTextField id="txtMailingZipCode" control={control} name="mailingZipCode" label="Zip Code" placeholder="Enter zip code" inputFormat="zip" />
            <FormSelect id="ddlMailingCountry" control={control} name="mailingCountry" label="Country" placeholder="Select country" options={countryOptions} />
          </FormGrid>
        </Show>
      </DonorProfileSection>

      <DonorProfileSection singlePanel={singlePanel} id="sectionBackground" icon={<Icon as={BookUser} />} title="Background">
        <FormGrid cols={4}>
          <FormTextField id="txtEducationLevel" control={control} name="educationLevel" label="Education Level" placeholder="Enter education level" maxLength={DONOR_FIELD_LIMITS.educationLevel} />
          <FormTextField id="txtCollegeAttended" control={control} name="collegeAttended" label="College Attended" placeholder="Enter college attended" maxLength={DONOR_FIELD_LIMITS.collegeAttended} />
          <FormTextField id="txtHighSchoolAttended" control={control} name="highSchoolAttended" label="High School Attended" placeholder="Enter high school attended" maxLength={DONOR_FIELD_LIMITS.highSchoolAttended} />
          <FormTextField id="txtOccupation" control={control} name="occupation" label="Occupation" placeholder="Enter occupation" maxLength={DONOR_FIELD_LIMITS.occupation} />
        </FormGrid>
        <FormTextarea id="txtInterests" control={control} name="interests" label="Interests" placeholder="Enter interests" maxLength={DONOR_FIELD_LIMITS.interests} />
      </DonorProfileSection>
      {singlePanel ? extraSections : null}
    </>
  )
  return singlePanel ? <FormPanel footer={footer}>{sections}</FormPanel> : sections
}
