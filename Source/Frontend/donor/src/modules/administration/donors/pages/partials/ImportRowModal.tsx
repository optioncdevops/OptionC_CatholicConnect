import { Check, X, BookUser, MapPin, UserRound } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection } from '@app/components/form'
import { FormPhoneField, FormRadioGroup, FormSelect, FormTextField, type Option } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import type { DonorImportFields, DonorImportPreviewRow } from '../../types/Donor.types'
import { IMPORT_GENDER_OPTIONS, toImportFormValues } from '../../utils/donorUtils'
import { DONOR_FIELD_LIMITS, donorImportRowSchema } from '../../validators/Donor.validator'

interface ImportRowModalProps {
  /** The preview row to edit; `undefined` closes the dialog. */
  row: DonorImportPreviewRow | undefined
  /** The e-mails of the other rows of the file. */
  otherEmails: readonly string[]
  stateOptions: Option[]
  /** The Country choices (the value is the country name the template holds). */
  countryOptions: Option[]
  pageTitle: string
  onSave: (values: DonorImportFields) => void
  onClose: () => void
}

/** The fields of the dialog; mounted only while a row is open, so every opening starts from that row. */
function ImportRowForm({ row, otherEmails, stateOptions, countryOptions, pageTitle, onSave, onClose }: Omit<ImportRowModalProps, 'row'> & { row: DonorImportPreviewRow }) {
  //#region Form
  const stateCodes = stateOptions.map((option) => option.value)
  const countryNames = countryOptions.map((option) => option.value)
  const { control, handleSubmit } = useForm<DonorImportFields>({ resolver: zodResolver(donorImportRowSchema(stateCodes, countryNames, otherEmails, todayIsoDate())), defaultValues: toImportFormValues(row) })
  //#endregion

  //#region Handlers
  const handleValid = (values: DonorImportFields) => { onSave(values) }
  const handleInvalid = (errors: FieldErrors<DonorImportFields>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formImportRow" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }}>
      <FormRequiredNote id="txtImportRowRequiredNote" placement="inline" />
      <FormSection id="sectionImportPersonal" icon={<Icon as={UserRound} />} title="Personal Details">
        <FormGrid cols={3}>
          <FormTextField id="txtImportFirstName" control={control} name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={DONOR_FIELD_LIMITS.firstName} />
          <FormTextField id="txtImportLastName" control={control} name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={DONOR_FIELD_LIMITS.lastName} />
          <FormRadioGroup id="rdoImportGender" control={control} name="gender" legend="Gender" required inline options={[...IMPORT_GENDER_OPTIONS]} />
          <FormTextField id="txtImportEmail" control={control} name="email" label="Email" type="email" required placeholder="Enter email" maxLength={DONOR_FIELD_LIMITS.email} />
          <FormTextField id="txtImportDateOfBirth" control={control} name="dateOfBirth" label="Date Of Birth" required placeholder="MM/DD/YYYY" />
          <FormTextField id="txtImportJoinDate" control={control} name="joinDate" label="Join Date" placeholder="MM/DD/YYYY" />
          <FormPhoneField id="txtImportPhoneNumber" control={control} name="phoneNumber" label="Phone Number" required placeholder="(###) ###-####" />
          <FormPhoneField id="txtImportHomeNumber" control={control} name="homeNumber" label="Home Number" placeholder="(###) ###-####" />
          <FormPhoneField id="txtImportWorkNumber" control={control} name="workNumber" label="Work Number" placeholder="(###) ###-####" />
        </FormGrid>
      </FormSection>
      <FormSection id="sectionImportAddress" icon={<Icon as={MapPin} />} title="Physical Address">
        <FormGrid cols={2}>
          <FormTextField id="txtImportAddress1" control={control} name="physicalAddress1" label="Address 1" placeholder="Enter address line 1" maxLength={DONOR_FIELD_LIMITS.address} />
          <FormTextField id="txtImportAddress2" control={control} name="physicalAddress2" label="Address 2" placeholder="Enter address line 2" maxLength={DONOR_FIELD_LIMITS.address} />
        </FormGrid>
        <FormGrid cols={4}>
          <FormTextField id="txtImportCity" control={control} name="physicalCity" label="City" placeholder="Enter city" maxLength={DONOR_FIELD_LIMITS.city} />
          <FormSelect id="ddlImportState" control={control} name="physicalState" label="State" placeholder="Select state" options={stateOptions} />
          <FormTextField id="txtImportZipCode" control={control} name="physicalZipCode" label="Zip Code" placeholder="Enter zip code" inputFormat="zip" />
          <FormSelect id="ddlImportCountry" control={control} name="physicalCountry" label="Country" placeholder="Select country" options={countryOptions} />
        </FormGrid>
      </FormSection>
      <FormSection id="sectionImportOther" icon={<Icon as={BookUser} />} title="Education, Occupation And Interests">
        <FormGrid cols={3}>
          <FormTextField id="txtImportEducationLevel" control={control} name="educationLevel" label="Education Level" placeholder="Enter education level" maxLength={DONOR_FIELD_LIMITS.educationLevel} />
          <FormTextField id="txtImportCollegeAttended" control={control} name="collegeAttended" label="College Attended" placeholder="Enter college attended" maxLength={DONOR_FIELD_LIMITS.collegeAttended} />
          <FormTextField id="txtImportHighSchoolAttended" control={control} name="highSchoolAttended" label="High School Attended" placeholder="Enter high school attended" maxLength={DONOR_FIELD_LIMITS.highSchoolAttended} />
          <FormTextField id="txtImportOccupation" control={control} name="occupation" label="Occupation" placeholder="Enter occupation" maxLength={DONOR_FIELD_LIMITS.occupation} />
          <FormTextField id="txtImportInterests" control={control} name="interests" label="Interests" placeholder="Enter interests" maxLength={DONOR_FIELD_LIMITS.interests} />
        </FormGrid>
      </FormSection>
      <FormActions variant="inline">
        <Button id="btnSaveImportRow" type="submit" variant="primary" startIcon={<Icon as={Check} />}>Save</Button>
        <Button id="btnCancelImportRow" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/**
 * Edit Row of the import preview (the legacy grid was editable): the Admin corrects one row in the browser; nothing is sent until Save of the
 * wizard, where the server checks every row again.
 */
export function ImportRowModal({ row, onClose, ...rest }: ImportRowModalProps) {
  return (
    <Modal id="dlgEditImportRow" open={row !== undefined} onClose={onClose} title="Edit Row" size="xl">
      {row ? <ImportRowForm key={row.rowNumber} row={row} onClose={onClose} {...rest} /> : null}
    </Modal>
  )
}
