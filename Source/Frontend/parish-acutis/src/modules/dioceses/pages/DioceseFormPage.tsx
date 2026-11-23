import { useCallback, useMemo, useState } from 'react'
import { Save, Trash2, Undo2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormFileDropzone, FormGrid, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField, FormAddressLines } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Avatar, Button, PageSpinner, Icon } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { idToText } from '@app/utilities/valueConvert'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateDiocese, useDiocese, useDioceseLogo, useDioceseOptions, useUpdateDiocese } from '../hooks/useDioceses'
import type { DioceseFormValues } from '../types/Diocese.types'
import { DIOCESE_GENDER_OPTIONS, DIOCESE_PATHS, dioceseIdFromState, emptyDiocese, toCreateInput, toFormValues, toUpdateInput } from '../utils/dioceseUtils'
import { DIOCESE_FIELD_LIMITS, DIOCESE_FILE_LIMITS, DIOCESE_UNITED_STATES_ID, dioceseSchema } from '../validators/Diocese.validator'

const PAGE_TITLE = 'Diocese Details'

/** Add (`/add-diocese-details`) and edit (`/edit-diocese-details`, the id in `location.state`) a diocese with its administrator (legacy `/add-diocese-details/:id`). */
export default function DioceseFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === DIOCESE_PATHS.edit
  const id = isEdit ? dioceseIdFromState(location.state) : undefined
  const access = useFeatureAccess(DIOCESE_PATHS.list)
  const existing = useDiocese(id)
  const options = useDioceseOptions()
  const savedLogo = useDioceseLogo(id, existing.data?.hasLogo)
  const savedLogoUrl = useObjectUrl(savedLogo.data)
  const create = useCreateDiocese()
  const update = useUpdateDiocese(id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const countries = options.data?.countries
  const statesRequired = useCallback((countryId: string) => countries?.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false, [countries])
  // The administrator's password is required on an add, and on the edit of a diocese that has no administrator account yet.
  const passwordRequired = !isEdit || (existing.data !== undefined && existing.data.adminEmail === null)
  const schema = useMemo(() => dioceseSchema(passwordRequired, statesRequired), [passwordRequired, statesRequired])

  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<DioceseFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyDiocese(DIOCESE_UNITED_STATES_ID),
    values: existing.data ? toFormValues(existing.data) : undefined,
  })

  const [name, countryId, stateId, logo, removeLogo] = useWatch({ control, name: ['name', 'countryId', 'stateId', 'logo', 'removeLogo'] })
  //#endregion

  //#region Functions
  const hasStates = statesRequired(countryId)
  const allStates = options.data?.states
  const countryStates = useMemo(() => (allStates ?? []).filter((state) => idToText(state.countryId) === countryId), [allStates, countryId])
  const stateIsStale = options.data !== undefined && (!hasStates || !countryStates.some((state) => idToText(state.stateId) === stateId))
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  const newLogoUrl = useObjectUrl(logo[0])
  const shownLogoUrl = newLogoUrl ?? (removeLogo ? undefined : savedLogoUrl)
  const today = todayIsoDate()
  //#endregion

  //#region Effects
  // The chosen state is cleared when the chosen country has no states, or does not hold it (the API refuses the pair).
  useClearStaleValue(stateIsStale, stateId !== '', clearState)
  //#endregion

  //#region Handlers
  const handleValid = async (values: DioceseFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, isEdit ? await update.mutateAsync(toUpdateInput(values)) : await create.mutateAsync(toCreateInput(values)))
      void navigate(DIOCESE_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<DioceseFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={DIOCESE_PATHS.list} replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formDiocese" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information">
          <Stack gap={2}>
            <FormFileDropzone id="fileDioceseLogo" control={control} name="logo" label="Upload Diocese Logo" extensions={DIOCESE_FILE_LIMITS.extensions} maxSizeMb={DIOCESE_FILE_LIMITS.maxSizeMb} preview={<Avatar name={name.trim() || 'Diocese'} src={shownLogoUrl} size="lg" />} />
            <Show when={isEdit && existing.data?.hasLogo && logo.length === 0}>
              <Button startIcon={<Icon as={removeLogo ? Undo2 : Trash2} />} id="btnRemoveLogo" variant="outline" onClick={() => { setValue('removeLogo', !removeLogo, { shouldDirty: true }) }}>{removeLogo ? 'Keep Logo' : 'Remove Logo'}</Button>
            </Show>
          </Stack>
          <FormGrid>
            <FormTextField id="txtCode" control={control} name="code" label="Id" required autoFocus placeholder="Enter id" maxLength={DIOCESE_FIELD_LIMITS.code} />
            <FormTextField id="txtName" control={control} name="name" label="Diocese Name" required placeholder="Enter diocese name" maxLength={DIOCESE_FIELD_LIMITS.name} />
            <FormTextField id="txtMotto" control={control} name="motto" label="Motto" placeholder="Enter motto" maxLength={DIOCESE_FIELD_LIMITS.motto} />
            <FormTextField id="dtpStartDate" control={control} name="startedOn" label="Start Date" type="date" required placeholder="Select start date" max={today} />
            <FormTextField id="dtpEstablishmentDate" control={control} name="establishedOn" label="Establishment Date" type="date" required placeholder="Select establishment date" max={today} />
          </FormGrid>
          <FormSwitch id="chkTemporarilyClosed" control={control} name="isClosed" label="Temporarily Closed" />
        </FormSection>

        <FormSection id="sectionAddressDetails" title="Address Details">
          <FormGrid cols={4}>
            <FormSpan><FormAddressLines control={control} id="txtaAddress" name1="addressLine1" name2="addressLine2" label="Address" required maxLength={DIOCESE_FIELD_LIMITS.address} /></FormSpan>
            <FormTextField id="txtCity" control={control} name="city" label="City" required placeholder="Enter city" maxLength={DIOCESE_FIELD_LIMITS.city} />
            <FormSelect id="ddlCountry" control={control} name="countryId" label="Country" required placeholder="Select country" options={(countries ?? []).map((country) => ({ value: idToText(country.countryId), label: country.countryName }))} />
            <Show when={hasStates}>
              <FormSelect id="ddlState" control={control} name="stateId" label="State" required placeholder="Select state" options={countryStates.map((state) => ({ value: idToText(state.stateId), label: state.stateName }))} />
            </Show>
            <FormTextField id="txtZipCode" control={control} name="zipCode" label="Zip Code" required placeholder="Enter zip code" maxLength={DIOCESE_FIELD_LIMITS.zip} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionContactDetails" title="Contact Details">
          <FormGrid cols={4}>
            <FormTextField id="txtMobileNumber" control={control} name="mobile" label="Mobile Number" type="tel" required placeholder="Enter mobile number" maxLength={DIOCESE_FIELD_LIMITS.phone} />
            <FormTextField id="txtPhone" control={control} name="phone" label="Phone (Landline)" type="tel" placeholder="Enter phone" maxLength={DIOCESE_FIELD_LIMITS.phone} />
            <FormTextField id="txtDioceseEmail" control={control} name="email" label="Diocese Email" type="email" required placeholder="Enter diocese email" maxLength={DIOCESE_FIELD_LIMITS.email} autoComplete="off" />
            <FormTextField id="txtFax" control={control} name="fax" label="Fax" inputMode="numeric" placeholder="Enter fax" maxLength={DIOCESE_FIELD_LIMITS.fax} />
            <FormSpan><FormTextField id="txtWebsite" control={control} name="website" label="Website" type="url" placeholder="Enter website" maxLength={DIOCESE_FIELD_LIMITS.website} /></FormSpan>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionSchoolSystemLink" title="School System Link" description="Links the diocese to the legacy school system. Both ids are needed: without them the school pages of the Diocese portal answer that the diocese is not linked. Every user of the diocese reaches the school pages its menu rights allow.">
          <FormGrid>
            <FormTextField id="txtLegacyDioceseId" control={control} name="legacyDioceseId" label="Legacy Diocese Id" inputMode="numeric" placeholder="Enter legacy diocese id" maxLength={DIOCESE_FIELD_LIMITS.legacyIdDigits} autoComplete="off" hint="The diocese id in the legacy school system; no other diocese may use it." />
            <FormTextField id="txtLegacyUserId" control={control} name="legacyUserId" label="Legacy User Id" inputMode="numeric" placeholder="Enter legacy user id" maxLength={DIOCESE_FIELD_LIMITS.legacyIdDigits} autoComplete="off" hint="The legacy user every call of the diocese is made as. Leave both empty to remove the link." />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionUserAccount" title="User Account" description="The administrator of the diocese signs in to the Diocese portal with this account.">
          <FormGrid>
            <FormTextField id="txtAdminFirstName" control={control} name="adminFirstName" label="First Name" required placeholder="Enter first name" maxLength={DIOCESE_FIELD_LIMITS.adminName} />
            <FormTextField id="txtAdminLastName" control={control} name="adminLastName" label="Last Name" required placeholder="Enter last name" maxLength={DIOCESE_FIELD_LIMITS.adminName} />
          </FormGrid>
          <FormRadioGroup id="rdoAdminGender" control={control} name="adminGender" legend="Gender" required inline options={[...DIOCESE_GENDER_OPTIONS]} />
          <FormGrid>
            <FormTextField id="txtAdminEmail" control={control} name="adminEmail" label="Email" type="email" required placeholder="Enter email" maxLength={DIOCESE_FIELD_LIMITS.email} autoComplete="off" />
            <Show when={passwordRequired}>
              <FormTextField id="txtPassword" control={control} name="password" label="Password" type="password" required placeholder="Enter password" maxLength={DIOCESE_FIELD_LIMITS.passwordMax} autoComplete="new-password" hint="8 to 40 characters with an upper-case letter, a lower-case letter, a digit and a special character." />
              <FormTextField id="txtConfirmPassword" control={control} name="confirmPassword" label="Confirm Password" type="password" required placeholder="Re-enter password" maxLength={DIOCESE_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
            </Show>
            <Show when={!passwordRequired}>
              <FormTextField id="txtNewPassword" control={control} name="password" label="New Password" type="password" placeholder="Enter new password" maxLength={DIOCESE_FIELD_LIMITS.passwordMax} autoComplete="new-password" hint="Leave empty to keep the current password." />
              <FormTextField id="txtConfirmNewPassword" control={control} name="confirmPassword" label="Confirm New Password" type="password" placeholder="Re-enter new password" maxLength={DIOCESE_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
            </Show>
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveDiocese" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelDiocese" variant="outline" onClick={() => { void navigate(DIOCESE_PATHS.list) }}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
