import { useCallback, useMemo, useState } from 'react'
import { Save, Trash2, Undo2, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormFileUpload, FormGrid, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormTextField } from '@app/components/form'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Avatar, Button, PageSpinner, Icon } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCountries, useStates } from '../hooks/useLookups'
import { useCreateUser, useRoles, useUpdateUser, useUser, useUserPhoto } from '../hooks/useUsers'
import type { UserFormValues } from '../types/User.types'
import { GENDER_OPTIONS, STATUS_OPTIONS, USER_PATHS, countryOptions, emptyUser, roleOptions, stateOptions, toCreateInput, toFormValues, toUpdateInput, userIdFromState } from '../utils/userUtils'
import { UNITED_STATES_ID, USER_FIELD_LIMITS, USER_FILE_LIMITS, USER_PASSWORD_HINT, userSchema } from '../validators/User.validator'

/** Add (`/add-user-details`) and edit (`/edit-user-details`, the id in `location.state`) an Acutis user. */
export default function UserFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { pathname, state: routeState } = useLocation()
  const id = userIdFromState(routeState)
  const isEdit = pathname === USER_PATHS.edit
  const access = useFeatureAccess(USER_PATHS.list)
  const existing = useUser(id)
  const roles = useRoles()
  const countries = useCountries()
  const savedPhoto = useUserPhoto(id, existing.data?.hasPhoto)
  const savedPhotoUrl = useObjectUrl(savedPhoto.data)
  const create = useCreateUser()
  const update = useUpdateUser(id)
  //#endregion

  //#region States
  const pageTitle = isEdit ? 'Edit User Details' : 'Add User Details'
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const statesRequired = useCallback((countryId: string) => countries.data?.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false, [countries.data])
  const schema = useMemo(() => userSchema(!isEdit, statesRequired), [isEdit, statesRequired])
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<UserFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyUser(UNITED_STATES_ID),
    values: existing.data ? toFormValues(existing.data, UNITED_STATES_ID) : undefined,
  })
  const [firstName, lastName, countryId, stateId, photo, removePhoto] = useWatch({ control, name: ['firstName', 'lastName', 'countryId', 'stateId', 'photo', 'removePhoto'] })
  //#endregion

  //#region Functions
  const hasStates = statesRequired(countryId)
  const states = useStates(toPositiveInt(countryId) ?? 0, hasStates)
  const stateIsStale = !hasStates || (states.data !== undefined && !states.data.some((state) => idToText(state.stateId) === stateId))
  const newPhotoUrl = useObjectUrl(photo[0])
  const shownPhotoUrl = newPhotoUrl ?? (removePhoto ? undefined : savedPhotoUrl)
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  //#endregion

  //#region Effects
  useClearStaleValue(stateIsStale, stateId !== '', clearState)
  //#endregion

  //#region Handlers
  const handleValid = async (values: UserFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, isEdit ? await update.mutateAsync(toUpdateInput(values)) : await create.mutateAsync(toCreateInput(values)))
      void navigate(USER_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<UserFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors).join(' ')) }

  const handleCancel = () => { void navigate(USER_PATHS.list) }

  const handleTogglePhoto = () => { setValue('removePhoto', !removePhoto, { shouldDirty: true }) }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={USER_PATHS.list} replace />
  if ((isEdit && existing.isLoading) || roles.isLoading || countries.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
  if (roles.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(roles.error)}</Alert>
  if (countries.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(countries.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id="formUser" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information">
          <Stack gap={4}>
            <Avatar name={`${firstName} ${lastName}`.trim() || 'User'} src={shownPhotoUrl} size="lg" />
            <FormFileUpload id="filePhoto" control={control} name="photo" label="Upload Image" extensions={USER_FILE_LIMITS.extensions} maxSizeMb={USER_FILE_LIMITS.maxSizeMb} />
            <Show when={isEdit && existing.data?.hasPhoto && photo.length === 0}>
              <Button startIcon={<Icon as={removePhoto ? Undo2 : Trash2} />} id="btnRemovePhoto" variant="outline" onClick={handleTogglePhoto}>{removePhoto ? 'Keep Photo' : 'Remove Photo'}</Button>
            </Show>
          </Stack>
          <FormGrid cols={3}>
            <FormTextField id="txtFirstName" control={control} name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={USER_FIELD_LIMITS.firstName} />
            <FormTextField id="txtMiddleName" control={control} name="middleName" label="Middle Name" placeholder="Enter middle name" maxLength={USER_FIELD_LIMITS.middleName} />
            <FormTextField id="txtLastName" control={control} name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={USER_FIELD_LIMITS.lastName} />
          </FormGrid>
          <FormRadioGroup id="rdoGender" control={control} name="gender" legend="Gender" required inline options={GENDER_OPTIONS} />
        </FormSection>

        <FormSection id="sectionContactDetails" title="Contact Details">
          <FormGrid cols={3}>
            <FormTextField id="txtHomePhone" control={control} name="homePhone" label="Home Phone" type="tel" placeholder="Enter home phone" maxLength={USER_FIELD_LIMITS.phone} />
            <FormTextField id="txtMobileNumber" control={control} name="cellPhone" label="Mobile Number" type="tel" required placeholder="Enter mobile number" maxLength={USER_FIELD_LIMITS.phone} />
            <FormTextField id="txtWorkPhone" control={control} name="officePhone" label="Work Phone" type="tel" required placeholder="Enter work phone" maxLength={USER_FIELD_LIMITS.phone} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionAddressDetails" title="Address Details">
          <FormGrid>
            <FormTextField id="txtAddressLine1" control={control} name="address1" label="Address Line 1" required placeholder="Enter address line 1" maxLength={USER_FIELD_LIMITS.address} />
            <FormTextField id="txtAddressLine2" control={control} name="address2" label="Address Line 2" placeholder="Enter address line 2" maxLength={USER_FIELD_LIMITS.address} />
            <FormTextField id="txtCity" control={control} name="city" label="City" required placeholder="Enter city" maxLength={USER_FIELD_LIMITS.city} />
            <FormSelect id="ddlCountry" control={control} name="countryId" label="Country" required placeholder="Select country" options={countryOptions(countries.data ?? [])} />
            <Show when={hasStates}>
              <FormSelect id="ddlState" control={control} name="stateId" label="State" required placeholder="Select state" loading={states.isLoading} options={stateOptions(states.data ?? [])} />
            </Show>
            <FormTextField id="txtZipCode" control={control} name="zipCode" label="Zip Code" required placeholder="Enter zip code" maxLength={USER_FIELD_LIMITS.zip} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionUserAccount" title="User Account" description={isEdit ? 'The password is not changed here.' : undefined}>
          <FormGrid>
            <FormTextField id="txtEmail" control={control} name="email" label="Email" type="email" required placeholder="Enter email" maxLength={USER_FIELD_LIMITS.email} autoComplete="off" />
            <FormSelect id="ddlRole" control={control} name="roleId" label="User Role" required placeholder="Select user role" options={roleOptions(roles.data ?? [])} />
            <Show when={!isEdit}>
              <FormTextField id="txtPassword" control={control} name="password" label="Password" type="password" required placeholder="Enter password" maxLength={USER_FIELD_LIMITS.passwordMax} autoComplete="new-password" hint={USER_PASSWORD_HINT} />
              <FormTextField id="txtConfirmPassword" control={control} name="confirmPassword" label="Confirm Password" type="password" required placeholder="Enter confirm password" maxLength={USER_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
            </Show>
          </FormGrid>
          <FormRadioGroup id="rdoStatus" control={control} name="isActive" legend="Status" inline options={STATUS_OPTIONS} />
        </FormSection>

        <FormActions>
          <Button startIcon={<Icon as={X} />} id="btnCancelUser" variant="outline" onClick={handleCancel}>Cancel</Button>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveUser" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
