import { useCallback, useEffect, useMemo, useState } from 'react'
import { Save, Trash2, Undo2, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormFileUpload, FormGrid, FormMultiSelect, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField } from '@app/components/form'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, Button, PageSpinner, Icon } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateParish, useParish, useParishLogo, useParishOptions, useUpdateParish } from '../hooks/useParishes'
import type { ParishFormValues } from '../types/Parish.types'
import { PARISH_GENDER_OPTIONS, emptyParish, parishIdFromState, toCreateInput, toFormValues, toUpdateInput } from '../utils/parishUtils'
import { PARISH_FIELD_LIMITS, PARISH_FILE_LIMITS, PARISH_PASSWORD_RULE_HINT, parishSchema } from '../validators/Parish.validator'

const PAGE_TITLE = 'Parish Details'

/**
 * Add (`/add-parish-details`) and edit (`/edit-parish-details`, the parish id in `location.state`) a parish with its administrator. The
 * diocese is chosen on an add and shown read only on an edit (the API cannot change it); the pastor and the clergy are chosen on an add
 * only (an edit shows them as text: they change in the Diocese portal); the state is saved on an edit.
 */
export default function ParishFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess('/parish-details')
  const isEdit = location.pathname === '/edit-parish-details'
  const id = isEdit ? parishIdFromState(location.state) : undefined
  const existing = useParish(id)
  const options = useParishOptions()
  const savedLogo = useParishLogo(id, existing.data?.hasLogo)
  const savedLogoUrl = useObjectUrl(savedLogo.data)
  const create = useCreateParish()
  const update = useUpdateParish(id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  // The administrator's password is required on an add, and on the edit of a parish that has no administrator account yet.
  const passwordRequired = !isEdit || (existing.data !== undefined && existing.data.adminEmail === null)
  const countries = options.data?.countries
  const statesRequired = useCallback((countryId: string) => countries?.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false, [countries])
  const schema = useMemo(() => parishSchema(!isEdit, passwordRequired, statesRequired), [isEdit, passwordRequired, statesRequired])

  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<ParishFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyParish(),
    values: existing.data ? toFormValues(existing.data) : undefined,
  })

  const [name, dioceseId, countryId, stateId, pastorId, associatePastorIds, assistantPastorIds, logo, removeLogo] = useWatch({
    control,
    name: ['name', 'dioceseId', 'countryId', 'stateId', 'pastorId', 'associatePastorIds', 'assistantPastorIds', 'logo', 'removeLogo'],
  })

  // The free pastors and the clergy of the chosen diocese (an add only): the lists of the page come from the call without a diocese.
  const people = useParishOptions(toPositiveInt(dioceseId), !isEdit && dioceseId !== '')
  const pastors = useMemo(() => (people.data?.pastors ?? []).map((person) => ({ value: idToText(person.personId), label: person.personName })), [people.data])
  const clergy = useMemo(() => (people.data?.clergy ?? []).map((person) => ({ value: idToText(person.personId), label: person.personName })), [people.data])

  const hasStates = statesRequired(countryId)
  const allStates = options.data?.states
  const countryStates = useMemo(() => (allStates ?? []).filter((item) => idToText(item.countryId) === countryId), [allStates, countryId])
  const newLogoUrl = useObjectUrl(logo[0])
  const shownLogoUrl = newLogoUrl ?? (removeLogo ? undefined : savedLogoUrl)
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const goToList = () => { void navigate('/parish-details') }
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  //#endregion

  //#region Effects
  // A chosen state is cleared when the chosen country has no states or does not hold it (the country changed); nothing is judged before the lists are loaded.
  const stateIsStale = allStates !== undefined && (!hasStates || !countryStates.some((item) => idToText(item.stateId) === stateId))
  useClearStaleValue(stateIsStale, stateId !== '', clearState)

  // A chosen pastor or clergy member that is not in the lists of the chosen diocese (the diocese changed, or none is chosen) is cleared.
  useEffect(() => {
    if (isEdit) return
    const free = new Set(pastors.map((option) => option.value))
    const listed = new Set(clergy.map((option) => option.value))
    if (pastorId && !free.has(pastorId)) setValue('pastorId', '')
    if (associatePastorIds.some((value) => !listed.has(value))) setValue('associatePastorIds', associatePastorIds.filter((value) => listed.has(value)))
    if (assistantPastorIds.some((value) => !listed.has(value))) setValue('assistantPastorIds', assistantPastorIds.filter((value) => listed.has(value)))
  }, [isEdit, pastors, clergy, pastorId, associatePastorIds, assistantPastorIds, setValue])
  //#endregion

  //#region Handlers
  const handleValid = async (values: ParishFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, isEdit ? await update.mutateAsync(toUpdateInput(values)) : await create.mutateAsync(toCreateInput(values)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ParishFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const handleSave = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to="/parish-details" replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>

  const parish = existing.data

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formParish" onSubmit={(e) => { void handleSave(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information">
          <FormGrid>
            <FormTextField control={control} id="txtParishCode" name="code" label="Id" required autoFocus placeholder="Enter id" maxLength={PARISH_FIELD_LIMITS.code} />
            <FormTextField control={control} id="txtParishName" name="name" label="Parish Name" required placeholder="Enter parish name" maxLength={PARISH_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtPatron" name="patron" label="Patron" required placeholder="Enter patron" maxLength={PARISH_FIELD_LIMITS.patron} />
            <FormSelect
              control={control}
              id="ddlDiocese"
              name="dioceseId"
              label="Diocese"
              required
              clearable={false}
              disabled={isEdit}
              placeholder="Select diocese"
              hint={isEdit ? 'The diocese cannot be changed after the parish is saved.' : undefined}
              options={(options.data?.dioceses ?? []).map((diocese) => ({ value: idToText(diocese.dioceseId), label: diocese.dioceseName }))}
            />
            <FormTextField control={control} id="dtpStartDate" name="startedOn" label="Start Date" type="date" required placeholder="Select start date" max={today} />
            <FormTextField control={control} id="dtpEstablishmentDate" name="establishedOn" label="Establishment Date" type="date" required placeholder="Select establishment date" max={today} />
          </FormGrid>
          <Stack gap={4}>
            <Avatar name={name.trim() || 'Parish'} src={shownLogoUrl} size="lg" />
            <FormFileUpload control={control} id="fileParishLogo" name="logo" label="Upload Parish Logo" extensions={PARISH_FILE_LIMITS.extensions} maxSizeMb={PARISH_FILE_LIMITS.maxSizeMb} />
            <Show when={isEdit && parish?.hasLogo && logo.length === 0}>
              <Button startIcon={<Icon as={removeLogo ? Undo2 : Trash2} />} id="btnRemoveParishLogo" variant="outline" onClick={() => { setValue('removeLogo', !removeLogo, { shouldDirty: true }) }}>{removeLogo ? 'Keep Logo' : 'Remove Logo'}</Button>
            </Show>
          </Stack>
        </FormSection>

        <FormSection id="sectionContactDetails" title="Contact Details">
          <FormGrid cols={4}>
            <FormSpan><FormTextField control={control} id="txtAddressLine1" name="addressLine1" label="Address Line 1" required placeholder="Enter address line 1" maxLength={PARISH_FIELD_LIMITS.address} /></FormSpan>
            <FormSpan><FormTextField control={control} id="txtAddressLine2" name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={PARISH_FIELD_LIMITS.address} /></FormSpan>
            <FormTextField control={control} id="txtCity" name="city" label="City" required placeholder="Enter city" maxLength={PARISH_FIELD_LIMITS.city} />
            <FormSelect control={control} id="ddlCountry" name="countryId" label="Country" required clearable={false} placeholder="Select country" options={(options.data?.countries ?? []).map((country) => ({ value: idToText(country.countryId), label: country.countryName }))} />
            <Show when={hasStates}>
              <FormSelect control={control} id="ddlState" name="stateId" label="State" required clearable={false} placeholder="Select state" options={countryStates.map((item) => ({ value: idToText(item.stateId), label: item.stateName }))} />
            </Show>
            <FormTextField control={control} id="txtZipCode" name="zipCode" label="Zip Code" required placeholder="Enter zip code" maxLength={PARISH_FIELD_LIMITS.zip} />
            <FormTextField control={control} id="txtMobileNumber" name="mobile" label="Mobile Number" type="tel" required placeholder="Enter mobile number" maxLength={PARISH_FIELD_LIMITS.phone} />
            <FormTextField control={control} id="txtLandline" name="landline" label="Phone (Landline)" type="tel" placeholder="Enter phone (landline)" maxLength={PARISH_FIELD_LIMITS.phone} />
            <FormTextField control={control} id="txtParishEmail" name="email" label="Parish Email" type="email" required placeholder="Enter parish email" maxLength={PARISH_FIELD_LIMITS.email} autoComplete="off" />
            <FormTextField control={control} id="txtWebsite" name="website" label="Website" type="url" placeholder="Enter website" maxLength={PARISH_FIELD_LIMITS.website} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionUserAccount" title="User Account" description="The administrator of the parish.">
          <FormGrid>
            <FormTextField control={control} id="txtAdminFirstName" name="adminFirstName" label="First Name" required placeholder="Enter first name" maxLength={PARISH_FIELD_LIMITS.adminName} />
            <FormTextField control={control} id="txtAdminLastName" name="adminLastName" label="Last Name" required placeholder="Enter last name" maxLength={PARISH_FIELD_LIMITS.adminName} />
          </FormGrid>
          <FormRadioGroup control={control} id="rdoAdminGender" name="adminGender" legend="Gender" required inline options={PARISH_GENDER_OPTIONS} />
          <FormGrid>
            <FormTextField control={control} id="txtAdminEmail" name="adminEmail" label="Email" type="email" required placeholder="Enter email" maxLength={PARISH_FIELD_LIMITS.email} autoComplete="off" />
            <FormTextField
              control={control}
              id="txtPassword"
              name="password"
              label={passwordRequired ? 'Password' : 'New Password'}
              type="password"
              required={passwordRequired}
              placeholder={passwordRequired ? 'Enter password' : 'Enter new password'}
              maxLength={PARISH_FIELD_LIMITS.passwordMax}
              autoComplete="new-password"
              hint={passwordRequired ? PARISH_PASSWORD_RULE_HINT : 'Leave empty to keep the current password.'}
            />
            <FormTextField
              control={control}
              id="txtConfirmPassword"
              name="confirmPassword"
              label={passwordRequired ? 'Confirm Password' : 'Confirm New Password'}
              type="password"
              required={passwordRequired}
              placeholder={passwordRequired ? 'Enter confirm password' : 'Enter confirm new password'}
              maxLength={PARISH_FIELD_LIMITS.passwordMax}
              autoComplete="new-password"
            />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionSettings" title="Settings">
          <FormSwitch control={control} id="chkMemberRegistration" name="isMemberRegistrationEnabled" label="Enable Online Registration Link" />
        </FormSection>

        <Show when={!isEdit}>
          <FormSection id="sectionPastorAndClergy" title="Pastor And Clergy" description="Optional. Choose the diocese first: the lists hold the people of that diocese.">
            <FormGrid>
              <FormSelect control={control} id="ddlPastor" name="pastorId" label="Pastor" placeholder="Select pastor" loading={people.isFetching} disabled={dioceseId === ''} options={pastors} />
              <FormMultiSelect control={control} id="ddlAssociatePastors" name="associatePastorIds" label="Associate Pastors" placeholder="Select associate pastors" loading={people.isFetching} disabled={dioceseId === ''} options={clergy} />
              <FormMultiSelect control={control} id="ddlAssistantPastors" name="assistantPastorIds" label="Assistant Pastors" placeholder="Select assistant pastors" loading={people.isFetching} disabled={dioceseId === ''} options={clergy} />
            </FormGrid>
          </FormSection>
        </Show>
        <Show when={isEdit && parish}>
          <FormSection id="sectionPastorAndClergyInformation" title="Pastor And Clergy" description="Shown for information: they are changed in the Diocese portal.">
            <Stack gap={2}>
              <Text id="txtPastorName">{`Pastor: ${parish?.pastorName ?? '-'}`}</Text>
              <Text id="txtClergyCount">{`Clergy Members: ${String(parish?.clergyCount ?? 0)}`}</Text>
              <Text id="txtMissionParishCount">{`Mission Parishes: ${String(parish?.missionParishCount ?? 0)}`}</Text>
            </Stack>
          </FormSection>
        </Show>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveParish" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelParish" variant="outline" onClick={goToList}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
