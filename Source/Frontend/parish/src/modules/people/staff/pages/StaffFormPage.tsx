import { useCallback, useMemo, useState } from 'react'
import { Save, Trash2, Undo2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormFileDropzone, FormGrid, FormMultiSelect, FormRequiredNote, FormSection, FormSelect, FormSwitch, FormTextField } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Avatar, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import {
  useCreateStaff, useRemoveStaffSignature, useStaffMember, useStaffOptions, useStaffPhoto, useStaffSignature, useUpdateStaff, useUploadStaffSignature,
} from '../hooks/useStaff'
import type { StaffFormValues } from '../types/Staff.types'
import { STAFF_ROLE_ID, emptyStaff, staffIdFromState, toStaffFormValues, toStaffInput, toStaffUpdateInput } from '../utils/staffUtils'
import { STAFF_FIELD_LIMITS, STAFF_FILE_LIMITS, STAFF_PASSWORD_HINT, staffSchema } from '../validators/Staff.validator'
import { NotesCard } from './partials/NotesCard'
import { StaffAddressFields } from './partials/StaffAddressFields'
import { StaffSignatureField } from './partials/StaffSignatureField'

const PAGE_TITLE = 'Staff Details'

/** The gender values of the API: 0 male, 1 female. */
const GENDER_OPTIONS = [{ value: '0', label: 'Male' }, { value: '1', label: 'Female' }]

/**
 * Add (`/add-staff`) and edit (`/edit-staff`, the id in `location.state`) a staff member of the signed-in user's parish: the profile, the roles the
 * signed-in user may give (decided by the API, decision P24), the contact details (the data of My Profile), the photo and the sign-in account, saved
 * as one multipart form. The signature (printed on certificates) has its own calls: it is uploaded as soon as it is chosen on an edit and right after
 * the first save on an add. The Id is typed on an add only when the parish does not generate codes and never changes afterwards; on an edit an empty
 * password keeps the current one. The Notes card (edit only) saves on its own. Cancel and a saved form return to the list.
 */
export default function StaffFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess('/staff')
  const isEdit = location.pathname === '/edit-staff'
  const id = isEdit ? staffIdFromState(location.state) : undefined
  const existing = useStaffMember(id)
  const options = useStaffOptions()
  const savedPhoto = useStaffPhoto(id, existing.data?.staff.hasPhoto)
  const savedPhotoUrl = useObjectUrl(savedPhoto.data)
  const create = useCreateStaff()
  const update = useUpdateStaff()
  const signature = useStaffSignature(id)
  const uploadSignature = useUploadStaffSignature()
  const removeSignature = useRemoveStaffSignature()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [pendingSignature, setPendingSignature] = useState<File>()
  //#endregion

  //#region Form
  const setting = options.data?.setting
  const codeShown = !isEdit && setting !== undefined && !setting.isAutoCode
  const countries = options.data?.countries
  const stateRequired = useCallback((countryId: string) => countries?.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false, [countries])
  const schema = useMemo(() => staffSchema(codeShown, !isEdit, stateRequired), [codeShown, isEdit, stateRequired])
  const roles = options.data?.roles
  const values = useMemo(() => {
    if (isEdit) return existing.data ? toStaffFormValues(existing.data) : undefined
    return roles ? emptyStaff(roles.some((role) => idToText(role.id) === STAFF_ROLE_ID)) : undefined
  }, [isEdit, existing.data, roles])
  const { control, handleSubmit, setValue, formState: { isSubmitting, isDirty } } = useForm<StaffFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyStaff(false),
    values,
  })
  const [firstName, lastName, isPhysicalSameAsMailing, photo, removePhoto] = useWatch({ control, name: ['firstName', 'lastName', 'isPhysicalSameAsMailing', 'photo', 'removePhoto'] })
  const roleOptions = useMemo(() => (roles ?? []).map((role) => ({ value: idToText(role.id), label: role.name })), [roles])
  const newPhotoUrl = useObjectUrl(photo[0])
  const shownPhotoUrl = newPhotoUrl ?? (removePhoto ? undefined : savedPhotoUrl)
  const hasSavedPhoto = existing.data?.staff.hasPhoto === true
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const goToList = () => { void navigate('/staff') }
  //#endregion

  //#region Handlers
  const sendSignature = async (file: File) => {
    if (id === undefined) return
    try {
      notify.result(PAGE_TITLE, await uploadSignature.mutateAsync({ id, image: file }))
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
    }
  }

  const dropSignature = async () => {
    if (id === undefined) return
    try {
      notify.result(PAGE_TITLE, await removeSignature.mutateAsync(id))
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
    }
  }

  const handleValid = async (formValues: StaffFormValues) => {
    setFormError(undefined)
    try {
      if (id === undefined) {
        const result = await create.mutateAsync(toStaffInput(formValues))
        notify.result(PAGE_TITLE, result)
        if (pendingSignature) {
          try {
            await uploadSignature.mutateAsync({ id: result.data, image: pendingSignature })
          } catch (e) {
            notify.failure(PAGE_TITLE, e)
          }
        }
      } else {
        notify.result(PAGE_TITLE, await update.mutateAsync(toStaffUpdateInput(id, formValues)))
      }
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<StaffFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to="/staff" replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error || !options.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formStaff" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information">
          <FormGrid>
            <Show when={codeShown || isEdit}>
              <FormTextField control={control} id="txtStaffCode" name="code" label="Id" required={codeShown} disabled={isEdit} placeholder="Enter id" maxLength={STAFF_FIELD_LIMITS.code} hint={isEdit ? 'The id cannot be changed.' : undefined} />
            </Show>
            <FormSelect control={control} id="ddlPrefix" name="prefixId" label="Prefix" placeholder="Select prefix" options={options.data.prefixes.map((item) => ({ value: idToText(item.id), label: item.name }))} />
            <FormTextField control={control} id="txtFirstName" name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={STAFF_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtMiddleName" name="middleName" label="Middle Name" placeholder="Enter middle name" maxLength={STAFF_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtLastName" name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={STAFF_FIELD_LIMITS.name} />
            <FormSelect control={control} id="ddlGender" name="gender" label="Gender" required clearable={false} placeholder="Select gender" options={GENDER_OPTIONS} />
            <FormTextField control={control} id="dtpDateOfBirth" name="dateOfBirth" label="Date Of Birth" type="date" required placeholder="Select date of birth" max={today} />
            <FormSelect control={control} id="ddlBloodGroup" name="bloodGroupId" label="Blood Group" required clearable={false} placeholder="Select blood group" options={options.data.bloodGroups.map((item) => ({ value: idToText(item.id), label: item.code }))} />
            <FormSelect control={control} id="ddlMissionParish" name="missionParishId" label="Mission Parish" placeholder="Select mission parish" options={options.data.missionParishes.map((item) => ({ value: idToText(item.id), label: item.name }))} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionRoles" title="Roles">
          <FormGrid cols={2}>
            <FormSelect control={control} id="ddlPrimaryRole" name="primaryRoleId" label="Primary Role" required clearable={false} placeholder="Select primary role" options={roleOptions} />
            <FormMultiSelect control={control} id="ddlRoles" name="roleIds" label="Roles" placeholder="Select roles" options={roleOptions} hint="The primary role is always one of the roles." />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionContactDetails" title="Contact Details">
          <FormGrid cols={2}>
            <FormTextField control={control} id="txtMobileNumber" name="mobile" label="Mobile Number" type="tel" required inputFormat="phone" placeholder="Enter mobile number" />
            <FormTextField control={control} id="txtStaffEmail" name="email" label="Email" type="email" placeholder="Enter email" maxLength={STAFF_FIELD_LIMITS.email} autoComplete="off" />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionMailingAddress" title="Mailing Address">
          <StaffAddressFields control={control} setValue={setValue} options={options.data} kind="mailing" />
        </FormSection>

        <FormSection id="sectionPhysicalAddress" title="Physical Address">
          <Stack gap={4}>
            <FormSwitch control={control} id="chkPhysicalSameAsMailing" name="isPhysicalSameAsMailing" label="Same As Mailing Address" />
            <Show when={!isPhysicalSameAsMailing}>
              <StaffAddressFields control={control} setValue={setValue} options={options.data} kind="physical" />
            </Show>
          </Stack>
        </FormSection>

        <FormSection id="sectionPhoto" title="Photo">
          <Stack gap={2}>
            <FormFileDropzone control={control} id="filePhoto" name="photo" label="Upload Photo" extensions={STAFF_FILE_LIMITS.extensions} maxSizeMb={STAFF_FILE_LIMITS.maxSizeMb} preview={<Avatar name={`${firstName} ${lastName}`.trim() || 'Staff'} src={shownPhotoUrl} size="lg" />} />
            <Show when={hasSavedPhoto && photo.length === 0}>
              <Button startIcon={<Icon as={removePhoto ? Undo2 : Trash2} />} id="btnRemovePhoto" variant="outline" onClick={() => { setValue('removePhoto', !removePhoto, { shouldDirty: true }) }}>{removePhoto ? 'Keep Photo' : 'Remove Photo'}</Button>
            </Show>
          </Stack>
        </FormSection>

        <FormSection id="sectionSignature" title="Signature" description="A PNG or JPEG file of at most 1 MB, printed on the certificates this person signs; a new staff member's signature is uploaded after the first save.">
          <StaffSignatureField
            saved={signature.data}
            loading={signature.isLoading}
            pending={pendingSignature}
            onPendingChange={setPendingSignature}
            canWrite={access.canWrite}
            immediate={isEdit}
            busy={removeSignature.isPending || uploadSignature.isPending}
            onUpload={sendSignature}
            onRemove={dropSignature}
            pageTitle={PAGE_TITLE}
          />
        </FormSection>

        <FormSection id="sectionAccessSecurity" title="Access And Security">
          <Stack gap={4}>
            <FormGrid>
              <FormTextField control={control} id="txtLoginEmail" name="loginEmail" label="Sign-In Email" type="email" required placeholder="Enter sign-in email" maxLength={STAFF_FIELD_LIMITS.email} autoComplete="off" />
              <FormTextField control={control} id="txtPassword" name="password" label="Password" type="password" required={!isEdit} placeholder="Enter password" maxLength={STAFF_FIELD_LIMITS.passwordMax} autoComplete="new-password" hint={isEdit ? 'Leave empty to keep the current password.' : STAFF_PASSWORD_HINT} />
              <FormTextField control={control} id="txtConfirmPassword" name="confirmPassword" label="Confirm Password" type="password" required={!isEdit} placeholder="Enter confirm password" maxLength={STAFF_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
            </FormGrid>
            <FormSwitch fieldAligned control={control} id="chkAccountActive" name="isActive" label="Account Active" description="A disabled account cannot sign in." />
            <FormSwitch fieldAligned control={control} id="chkAccountLocked" name="isLocked" label="Locked Out Of Account" description="A locked account cannot sign in until it is unlocked." />
          </Stack>
        </FormSection>

        <FormActions variant="inline">
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveStaff" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelStaff" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={isEdit && id !== undefined}>
        <FormSection id="sectionNotes" title="Notes">
          <NotesCard staffId={id ?? 0} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
        </FormSection>
      </Show>
    </Stack>
  )
  //#endregion
}
