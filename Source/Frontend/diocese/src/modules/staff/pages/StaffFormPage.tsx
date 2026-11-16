import { useCallback, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from 'lucide-react'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormMultiSelect, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/form'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useRemoveStaffPhoto, useSaveStaff, useStaffMember, useStaffOptions, useStaffPhoto, useUploadStaffPhoto } from '../hooks/useStaff'
import type { StaffFormValues } from '../types/Staff.types'
import {
  STAFF_GENDER_OPTIONS, STAFF_PATHS, emptyStaff, staffIdFromState, toFormValues, toInput, toMissionParishOptions, toParishOptions, toPrimaryRoleOptions, toSelectOptions, toStateOptions,
} from '../utils/staffUtils'
import { STAFF_FIELD_LIMITS, staffSchema } from '../validators/Staff.validator'
import { StaffImageField } from './partials/StaffImageField'

const PAGE_TITLE = 'Staff Details'

/**
 * Add (`/add-staff`) and edit (`/edit-staff`, the id in `location.state`) a staff member (legacy `/add-staff`, `/add-staff/:id`). An add creates the sign-in account with its roles; an edit
 * keeps the password unless a new one is typed and never changes the code. The photo is uploaded as soon as it is chosen on an edit and right after the first save on an add.
 */
export default function StaffFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === STAFF_PATHS.edit
  const id = isEdit ? staffIdFromState(location.state) : undefined
  const access = useFeatureAccess(STAFF_PATHS.list)
  const existing = useStaffMember(id)
  const options = useStaffOptions()
  const save = useSaveStaff(id)
  const photo = useStaffPhoto(id, existing.data?.staff.hasPhoto ?? false)
  const uploadPhoto = useUploadStaffPhoto()
  const removePhoto = useRemoveStaffPhoto()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [pendingPhoto, setPendingPhoto] = useState<File>()
  //#endregion

  //#region Form
  const isAutoCode = options.data?.codeSetting.isAutoCode ?? false
  const schema = useMemo(() => staffSchema(!isEdit, !isAutoCode), [isEdit, isAutoCode])
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<StaffFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyStaff(),
    values: existing.data ? toFormValues(existing.data) : undefined,
  })
  const [roleIds, primaryRoleId, parishId, countryId, stateId, mailingCountryId, mailingStateId, missionParishId, mailingSameAsAddress] = useWatch({
    control,
    name: ['roleIds', 'primaryRoleId', 'parishId', 'countryId', 'stateId', 'mailingCountryId', 'mailingStateId', 'missionParishId', 'mailingSameAsAddress'],
  })
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const states = options.data?.states
  const missionParishes = options.data?.missionParishes
  const primaryIsStale = primaryRoleId !== '' && !roleIds.includes(primaryRoleId)
  const stateIsStale = states !== undefined && stateId !== '' && !states.some((state) => idToText(state.id) === stateId && idToText(state.countryId) === countryId)
  const mailingStateIsStale = states !== undefined && mailingStateId !== '' && !states.some((state) => idToText(state.id) === mailingStateId && idToText(state.countryId) === mailingCountryId)
  const missionParishIsStale = missionParishes !== undefined && parishId !== '' && missionParishId !== '' && !missionParishes.some((missionParish) => idToText(missionParish.id) === missionParishId && idToText(missionParish.parishId) === parishId)
  const clearPrimary = useCallback(() => { setValue('primaryRoleId', '', { shouldDirty: true }) }, [setValue])
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  const clearMailingState = useCallback(() => { setValue('mailingStateId', '', { shouldDirty: true }) }, [setValue])
  const clearMissionParish = useCallback(() => { setValue('missionParishId', '', { shouldDirty: true }) }, [setValue])
  //#endregion

  //#region Effects
  // The primary role is one of the selected roles, a state belongs to one country and a mission parish to one parish: when the choice they depend on changes, they are cleared.
  useClearStaleValue(primaryIsStale, primaryRoleId !== '', clearPrimary)
  useClearStaleValue(stateIsStale, stateId !== '', clearState)
  useClearStaleValue(mailingStateIsStale, mailingStateId !== '', clearMailingState)
  useClearStaleValue(missionParishIsStale, missionParishId !== '', clearMissionParish)
  //#endregion

  //#region Handlers
  const sendPhoto = async (file: File) => {
    if (id === undefined) return
    try {
      notify.result(PAGE_TITLE, await uploadPhoto.mutateAsync({ id, image: file }))
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
    }
  }

  const dropPhoto = async () => {
    if (id === undefined) return
    try {
      notify.result(PAGE_TITLE, await removePhoto.mutateAsync(id))
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
    }
  }

  const handleValid = async (values: StaffFormValues) => {
    setFormError(undefined)
    try {
      const result = await save.mutateAsync(toInput(values, !isEdit))
      notify.result(PAGE_TITLE, result)
      if (!isEdit && typeof result.data === 'number' && pendingPhoto) {
        try {
          await uploadPhoto.mutateAsync({ id: result.data, image: pendingPhoto })
        } catch (e) {
          notify.failure(PAGE_TITLE, e)
        }
      }
      void navigate(STAFF_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<StaffFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors).join(' '))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={STAFF_PATHS.list} replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  const o = options.data
  const showCode = isEdit || !isAutoCode

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formStaff" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information">
          <FormGrid>
            <FormSpan>
              <StaffImageField
                saved={photo.data}
                hasSaved={existing.data?.staff.hasPhoto ?? false}
                loading={photo.isLoading}
                pending={pendingPhoto}
                onPendingChange={setPendingPhoto}
                canWrite={access.canWrite}
                immediate={isEdit}
                busy={removePhoto.isPending || uploadPhoto.isPending}
                onUpload={sendPhoto}
                onRemove={dropPhoto}
                pageTitle={PAGE_TITLE}
              />
            </FormSpan>
            <Show when={showCode}>
              <FormTextField id="txtStaffCode" control={control} name="code" label="Id" required={!isEdit} disabled={isEdit} autoFocus={!isEdit} placeholder="Enter id" maxLength={STAFF_FIELD_LIMITS.code} />
            </Show>
            <FormSelect id="ddlPrefix" control={control} name="prefixId" label="Prefix" placeholder="Select prefix" clearable options={toSelectOptions(o?.prefixes ?? [])} />
            <FormTextField id="txtFirstName" control={control} name="firstName" label="First Name" required autoFocus={!showCode} placeholder="Enter first name" maxLength={STAFF_FIELD_LIMITS.name} />
            <FormTextField id="txtMiddleName" control={control} name="middleName" label="Middle Name" placeholder="Enter middle name" maxLength={STAFF_FIELD_LIMITS.middleName} />
            <FormTextField id="txtLastName" control={control} name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={STAFF_FIELD_LIMITS.name} />
            <FormRadioGroup id="rdoGender" control={control} name="gender" legend="Gender" required inline options={[...STAFF_GENDER_OPTIONS]} />
            <FormTextField id="dtpBirthDate" control={control} name="birthDate" label="Date Of Birth" type="date" placeholder="Select date of birth" max={today} />
            <FormSelect id="ddlBloodGroup" control={control} name="bloodGroupId" label="Blood Group" required placeholder="Select blood group" options={toSelectOptions(o?.bloodGroups ?? [])} />
            <FormSelect id="ddlParish" control={control} name="parishId" label="Parish" placeholder="Select parish" clearable options={toParishOptions(o?.parishes ?? [])} />
            <FormSelect id="ddlMissionParish" control={control} name="missionParishId" label="Mission Parish" placeholder="Select mission parish" clearable options={toMissionParishOptions(o?.missionParishes ?? [], parishId)} />
            <FormMultiSelect id="ddlRoles" control={control} name="roleIds" label="Roles" required placeholder="Select roles" options={toSelectOptions(o?.roles ?? [])} />
            <FormSelect id="ddlPrimaryRole" control={control} name="primaryRoleId" label="Primary Role" required placeholder="Select primary role" options={toPrimaryRoleOptions(o?.roles ?? [], roleIds)} />
            <FormTextField id="txtMobileNumber" control={control} name="mobile" label="Mobile Number" type="tel" required placeholder="(555) 555-5555" maxLength={STAFF_FIELD_LIMITS.mobile} />
            <FormTextField id="txtContactEmail" control={control} name="contactEmail" label="Email" type="email" placeholder="Enter email" maxLength={STAFF_FIELD_LIMITS.email} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionContactDetails" title="Contact Details">
          <FormGrid>
            <FormSpan><FormTextField id="txtAddressLine1" control={control} name="addressLine1" label="Address Line 1" required placeholder="Enter address line 1" maxLength={STAFF_FIELD_LIMITS.address} /></FormSpan>
            <FormSpan><FormTextField id="txtAddressLine2" control={control} name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={STAFF_FIELD_LIMITS.address} /></FormSpan>
            <FormTextField id="txtCity" control={control} name="city" label="City" required placeholder="Enter city" maxLength={STAFF_FIELD_LIMITS.city} />
            <FormSelect id="ddlCountry" control={control} name="countryId" label="Country" required placeholder="Select country" options={toSelectOptions(o?.countries ?? [])} />
            <FormSelect id="ddlState" control={control} name="stateId" label="State" required placeholder="Select state" options={toStateOptions(states ?? [], countryId)} />
            <FormTextField id="txtZipCode" control={control} name="zipCode" label="Zip Code" required placeholder="12345 or 12345-6789" maxLength={STAFF_FIELD_LIMITS.zip} />
            <FormSpan><FormCheckbox id="chkMailingSameAsAddress" control={control} name="mailingSameAsAddress" label="Same As Physical Address" /></FormSpan>
            <Show when={!mailingSameAsAddress}>
              <FormSpan><FormTextField id="txtMailingAddressLine1" control={control} name="mailingAddressLine1" label="Mailing Address Line 1" required placeholder="Enter mailing address line 1" maxLength={STAFF_FIELD_LIMITS.address} /></FormSpan>
              <FormSpan><FormTextField id="txtMailingAddressLine2" control={control} name="mailingAddressLine2" label="Mailing Address Line 2" placeholder="Enter mailing address line 2" maxLength={STAFF_FIELD_LIMITS.address} /></FormSpan>
              <FormTextField id="txtMailingCity" control={control} name="mailingCity" label="Mailing City" required placeholder="Enter mailing city" maxLength={STAFF_FIELD_LIMITS.city} />
              <FormSelect id="ddlMailingCountry" control={control} name="mailingCountryId" label="Mailing Country" required placeholder="Select mailing country" options={toSelectOptions(o?.countries ?? [])} />
              <FormSelect id="ddlMailingState" control={control} name="mailingStateId" label="Mailing State" required placeholder="Select mailing state" options={toStateOptions(states ?? [], mailingCountryId)} />
              <FormTextField id="txtMailingZipCode" control={control} name="mailingZipCode" label="Mailing Zip Code" required placeholder="12345 or 12345-6789" maxLength={STAFF_FIELD_LIMITS.zip} />
            </Show>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionAccessAndSecurity" title="Access And Security" description={isEdit ? 'Leave the password empty to keep the current one.' : undefined}>
          <FormGrid>
            <FormTextField id="txtLoginEmail" control={control} name="loginEmail" label="User Name" type="email" required placeholder="Enter user name" maxLength={STAFF_FIELD_LIMITS.email} autoComplete="off" />
            <FormTextField id="txtPassword" control={control} name="password" label={isEdit ? 'New Password' : 'Password'} type="password" required={!isEdit} placeholder={isEdit ? 'Enter new password' : 'Enter password'} maxLength={STAFF_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
            <FormTextField id="txtConfirmPassword" control={control} name="confirmPassword" label="Confirm Password" type="password" required={!isEdit} placeholder="Re-enter password" maxLength={STAFF_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
            <FormCheckbox id="chkIsLocked" control={control} name="isLocked" label="Locked Out Of Account" />
            <FormCheckbox id="chkIsActive" control={control} name="isActive" label="Account Is Active" />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionNotes" title="Notes">
          <FormTextarea id="txtaNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" rows={6} />
        </FormSection>

        <FormActions>
          <Button startIcon={<Icon as={X} />} id="btnCancelStaff" variant="outline" onClick={() => { void navigate(STAFF_PATHS.list) }}>Cancel</Button>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveStaff" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
