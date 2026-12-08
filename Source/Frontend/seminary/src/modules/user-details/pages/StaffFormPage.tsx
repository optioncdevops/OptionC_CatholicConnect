import { useCallback, useEffect, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { Image, MapPin, Save, ShieldCheck, UserRound, Users, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormCheckboxGroup, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAddStaff, useRemoveStaffPhoto, useStaff, useStaffOptions, useStaffPhoto, useUpdateStaff, useUploadStaffPhoto } from '../hooks/useStaff'
import type { StaffFormValues } from '../types/Staff.types'
import { STAFF_RIGHTS_PATH, USER_DETAILS_TITLE } from '../utils/seminariansUtils'
import { GROUP_OPTIONS, STAFF_GENDER_OPTIONS, STAFF_PATHS, isAdminRole, isUnitedStates, roleOptions, staffOptionList, stateIsStale, statesOfCountry, toStaffAddInput, toStaffFormValues, toStaffUpdateInput } from '../utils/staffUtils'
import { STAFF_FIELD_LIMITS, staffSchema } from '../validators/Staff.validator'
import { StaffImageField } from './partials/StaffImageField'

/**
 * Add Staff / Edit Staff (a page): the person's basic details, contact details and addresses, the photo, the sign-in e-mail and (for a person with no account yet) a first password with
 * the active and locked switches of the account, the role chosen from the list the stored procedure defines (the number is saved, the name is shown), the permission groups of an Admin,
 * and the dates of the access. A religious assigned by a congregation arrives without a role; the Admin gives it here. The edit identity travels in `location.state`
 * (`/edit-staff`, rule F-22). The photo is uploaded as soon as it is chosen on an edit and right after the first save on an add; a person who already has an account keeps their own
 * details when added again. The Confidential Documents right is not on this page: it is set on User Rights and kept when a person is saved.
 * Seminary API: `Staff/GetStaff`, `Staff/GetStaffOptions`, `Staff/SaveStaff`, `Staff/UpdateStaff`, `Staff/GetStaffPhoto`, `Staff/SaveStaffPhoto`, `Staff/DeleteStaffPhoto`.
 */
export default function StaffFormPage() {
  //#region Hooks
  const location = useLocation()
  const navigate = useNavigate()
  const staffId = (location.state as { id?: number } | null)?.id ?? null
  const editing = location.pathname === STAFF_PATHS.edit
  const access = useFeatureAccess(STAFF_RIGHTS_PATH)
  const { data: staff, isLoading: loadingStaff, error: staffError } = useStaff(editing ? staffId : null)
  const { data: options, isLoading: loadingOptions, error: optionsError } = useStaffOptions()
  const photo = useStaffPhoto(editing ? staffId : null, staff?.hasPhoto ?? false)
  const add = useAddStaff()
  const update = useUpdateStaff()
  const uploadPhoto = useUploadStaffPhoto()
  const removePhoto = useRemoveStaffPhoto()
  //#endregion

  //#region States
  const [error, setError] = useState<string>()
  const [pendingPhoto, setPendingPhoto] = useState<File>()
  //#endregion

  //#region Form
  const title = editing ? (staff && staff.roleNames === '' ? 'Give Role' : 'Edit Staff') : 'Add Staff'
  const saving = add.isPending || update.isPending
  const today = todayIsoDate()
  const schema = useMemo(() => staffSchema(today), [today])
  const { control, handleSubmit, reset, setValue, formState: { isDirty } } = useForm<StaffFormValues>({ resolver: zodResolver(schema), mode: 'onBlur', defaultValues: toStaffFormValues(undefined) })
  const [roleId, countryId, stateId, mailingCountryId, mailingStateId, mailingSameAsAddress] = useWatch({ control, name: ['roleId', 'countryId', 'stateId', 'mailingCountryId', 'mailingStateId', 'mailingSameAsAddress'] })
  const roleChoices = useMemo(() => roleOptions(options?.roles), [options])
  const prefixChoices = useMemo(() => staffOptionList(options?.prefixes), [options])
  const countryChoices = useMemo(() => staffOptionList(options?.countries), [options])
  const stateChoices = useMemo(() => statesOfCountry(options?.states, countryId), [options, countryId])
  const mailingStateChoices = useMemo(() => statesOfCountry(options?.states, mailingCountryId), [options, mailingCountryId])
  const isAdmin = isAdminRole(roleId)
  const stateStale = stateIsStale(options?.states, stateId, countryId)
  const mailingStateStale = stateIsStale(options?.states, mailingStateId, mailingCountryId)
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  const clearMailingState = useCallback(() => { setValue('mailingStateId', '', { shouldDirty: true }) }, [setValue])
  //#endregion

  //#region Effects
  useEffect(() => {
    if (editing && staff) reset(toStaffFormValues(staff))
  }, [editing, staff, reset])

  // A state belongs to one country: when the country changes, a state of another country is cleared.
  useClearStaleValue(stateStale, stateId !== '', clearState)
  useClearStaleValue(mailingStateStale, mailingStateId !== '', clearMailingState)
  //#endregion

  //#region Handlers
  const sendPhoto = async (file: File) => {
    if (staffId === null) return
    try {
      notify.result(title, await uploadPhoto.mutateAsync({ id: staffId, image: file }))
    } catch (e) {
      notify.failure(title, e)
    }
  }

  const dropPhoto = async () => {
    if (staffId === null) return
    try {
      notify.result(title, await removePhoto.mutateAsync(staffId))
    } catch (e) {
      notify.failure(title, e)
    }
  }

  const finish = async (result: { statusCode: number; statusMessage: string; data?: unknown }) => {
    notify.result(USER_DETAILS_TITLE, result)
    if (!editing && typeof result.data === 'number' && pendingPhoto) {
      try {
        await uploadPhoto.mutateAsync({ id: result.data, image: pendingPhoto })
      } catch (e) {
        notify.failure(title, e)
      }
    }
    void navigate(STAFF_PATHS.list)
  }

  const submit = handleSubmit(async (values) => {
    setError(undefined)
    try {
      if (!editing || staffId === null) await finish(await add.mutateAsync(toStaffAddInput(values)))
      else await finish(await update.mutateAsync(toStaffUpdateInput(staffId, values, staff)))
    } catch (e) {
      setError(errorMessage(e))
    }
  }, (errors) => { notify.error(title, collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  if (editing && staffId === null) return <Navigate to={STAFF_PATHS.list} replace />
  if ((editing && loadingStaff) || loadingOptions) return <PageSpinner />
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={title}
        description={editing ? 'Changing the email changes the sign-in of this person in every seminary.' : 'A person already in the portal keeps their own password and details; a new person needs a password.'}
        breadcrumbs={[{ label: USER_DETAILS_TITLE, to: STAFF_PATHS.list }, { label: title }]}
      />
      <Show when={staffError ?? optionsError}>
        <Alert tone="danger" title={title}>{errorMessage(staffError ?? optionsError)}</Alert>
      </Show>
      <FormRequiredNote id="txtStaffRequiredNote" />
      <Form id="formStaff" onSubmit={(e) => { void submit(e) }} error={error} errorTitle={title} dirty={isDirty} submitting={saving}>
        <FormSection id="sectionBasicInformation" title="Basic Information" icon={<Icon as={UserRound} />}>
          <FormGrid cols={3}>
            <FormSelect control={control} id="ddlPrefix" name="prefixId" label="Prefix" placeholder="Select prefix" options={prefixChoices} searchable={false} clearable={false} />
            <FormTextField control={control} id="txtFirstName" name="firstName" label="First Name" placeholder="Enter first name" maxLength={STAFF_FIELD_LIMITS.name} autoFocus required />
            <FormTextField control={control} id="txtMiddleName" name="middleName" label="Middle Name" placeholder="Enter middle name" maxLength={STAFF_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtLastName" name="lastName" label="Last Name" placeholder="Enter last name" maxLength={STAFF_FIELD_LIMITS.name} required />
            <FormSelect control={control} id="ddlGender" name="gender" label="Gender" placeholder="Select gender" options={STAFF_GENDER_OPTIONS} searchable={false} clearable={false} />
            <FormTextField control={control} id="dtpDateOfBirth" name="dateOfBirth" label="Date Of Birth" type="date" placeholder="Select date of birth" max={today} clearable={false} />
            <FormTextField control={control} id="txtPhone" name="phone" label="Phone" type="tel" inputFormat="phone" placeholder="Enter phone" maxLength={STAFF_FIELD_LIMITS.phone} />
            <FormTextField control={control} id="txtContactEmail" name="contactEmail" label="Contact Email" type="email" placeholder="Enter contact email" maxLength={STAFF_FIELD_LIMITS.email} hint="Not the sign-in email." />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionPhoto" title="Photo" icon={<Icon as={Image} />}>
          <FormGrid cols={3}>
            <StaffImageField
                    saved={photo.data}
                    hasSaved={staff?.hasPhoto ?? false}
                    loading={photo.isLoading}
                    pending={pendingPhoto}
                    onPendingChange={setPendingPhoto}
                    canWrite={access.canWrite}
                    immediate={editing}
                    busy={removePhoto.isPending || uploadPhoto.isPending}
                    onUpload={sendPhoto}
                    onRemove={dropPhoto}
                    pageTitle={title}
                  />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionPhysicalAddress" title="Address" icon={<Icon as={MapPin} />}>
          <FormGrid cols={3}>
            <FormTextField control={control} id="txtAddressLine1" name="addressLine1" label="Address Line 1" placeholder="Enter address line 1" maxLength={STAFF_FIELD_LIMITS.address} />
            <FormTextField control={control} id="txtAddressLine2" name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={STAFF_FIELD_LIMITS.address} />
            <FormTextField control={control} id="txtCity" name="city" label="City" placeholder="Enter city" maxLength={STAFF_FIELD_LIMITS.city} />
            <FormSelect control={control} id="ddlCountry" name="countryId" label="Country" placeholder="Select country" options={countryChoices} clearable={false} required />
            <FormSelect control={control} id="ddlState" name="stateId" label="State" placeholder="Select state" options={stateChoices} disabled={stateChoices.length === 0} required clearable={false} />
            <FormTextField control={control} id="txtZipCode" name="zipCode" label="Zip Code" inputFormat={isUnitedStates(countryId) ? 'zip' : undefined} placeholder="Enter zip code" maxLength={STAFF_FIELD_LIMITS.zip} />
            <FormSpan>
              <FormCheckbox control={control} id="chkMailingSameAsAddress" name="mailingSameAsAddress" label="Mailing Address Is The Same As The Address" />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <Show when={!mailingSameAsAddress}>
          <FormSection id="sectionMailingAddress" title="Mailing Address" icon={<Icon as={MapPin} />}>
            <FormGrid cols={3}>
              <FormTextField control={control} id="txtMailingAddressLine1" name="mailingAddressLine1" label="Address Line 1" placeholder="Enter address line 1" maxLength={STAFF_FIELD_LIMITS.address} />
              <FormTextField control={control} id="txtMailingAddressLine2" name="mailingAddressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={STAFF_FIELD_LIMITS.address} />
              <FormTextField control={control} id="txtMailingCity" name="mailingCity" label="City" placeholder="Enter city" maxLength={STAFF_FIELD_LIMITS.city} />
              <FormSelect control={control} id="ddlMailingCountry" name="mailingCountryId" label="Country" placeholder="Select country" options={countryChoices} clearable={false} required />
              <FormSelect control={control} id="ddlMailingState" name="mailingStateId" label="State" placeholder="Select state" options={mailingStateChoices} disabled={mailingStateChoices.length === 0} required clearable={false} />
              <FormTextField control={control} id="txtMailingZipCode" name="mailingZipCode" label="Zip Code" inputFormat={isUnitedStates(mailingCountryId) ? 'zip' : undefined} placeholder="Enter zip code" maxLength={STAFF_FIELD_LIMITS.zip} />
            </FormGrid>
          </FormSection>
        </Show>
        <FormSection id="sectionAccessSecurity" title="Access And Security" icon={<Icon as={ShieldCheck} />}>
          <FormGrid cols={3}>
            <FormTextField control={control} id="txtEmail" name="email" label="Email" type="email" placeholder="Enter email" maxLength={STAFF_FIELD_LIMITS.email} hint="The sign-in email. Changing it changes the sign-in of this person in every seminary." required />
            <Show when={!editing}>
              <FormTextField control={control} id="txtPassword" name="password" label="Password" type="password" placeholder="Enter password" maxLength={STAFF_FIELD_LIMITS.passwordMax} hint="Needed only when this email has no account yet." />
              <FormTextField control={control} id="txtConfirmPassword" name="confirmPassword" label="Confirm Password" type="password" placeholder="Enter confirm password" maxLength={STAFF_FIELD_LIMITS.passwordMax} />
            </Show>
            <FormSwitch control={control} id="chkIsActive" name="isActive" label="Active" description="An inactive account cannot sign in to any seminary." />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionRoleDates" title="Role And Dates" icon={<Icon as={Users} />}>
          <FormGrid cols={3}>
            <FormSelect control={control} id="ddlRole" name="roleId" label="Role" placeholder="Select role" options={roleChoices} searchable={false} clearable={false} required />
            <Show when={isAdmin}>
              <FormSpan>
                <FormCheckboxGroup control={control} id="chkPermissionGroups" name="groups" legend="Permission Groups" options={GROUP_OPTIONS} />
              </FormSpan>
            </Show>
            <FormTextField control={control} id="dtpStartDate" name="startDate" label="Start Date" type="date" placeholder="Select start date" required clearable={false} />
            <FormTextField control={control} id="dtpEndDate" name="endDate" label="End Date" type="date" placeholder="Select end date" hint="Access ends on this date." clearable={false} />
          </FormGrid>
        </FormSection>
        <FormActions>
          <Button id="btnSaveStaff" type="submit" startIcon={<Icon as={Save} />} loading={saving}>Save</Button>
          <Button id="btnCancelStaff" variant="outline" startIcon={<Icon as={X} />} onClick={() => { void navigate(STAFF_PATHS.list) }}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
