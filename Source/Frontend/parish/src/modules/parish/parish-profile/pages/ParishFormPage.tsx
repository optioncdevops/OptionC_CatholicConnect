import { useCallback, useMemo, useState } from 'react'
import { Save, Trash2, Undo2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormFileDropzone, FormGrid, FormMultiSelect, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea, InputField, FormAddressLines, FormRichTextEditor } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Avatar, Button, Icon, PageSpinner } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useParishLogo, useParishProfile, useParishProfileOptions, useUpdateParishProfile } from '../hooks/useParishProfile'
import type { ParishProfileFormValues } from '../types/ParishProfile.types'
import { emptyParishProfile, toFormValues, toUpdateInput } from '../utils/parishProfileUtils'
import { PARISH_PROFILE_FIELD_LIMITS, PARISH_PROFILE_FILE_LIMITS, parishProfileSchema } from '../validators/ParishProfile.validator'

const PAGE_TITLE = 'Edit Parish'

/**
 * Edit Parish (legacy `edit-parish-profile`): the place details, the vicariate, the parish priest, the pastors and other clergy, the landmark, the history and the logo of the
 * signed-in user's parish. The id and the diocese are shown and never change (the legacy form could move the parish to another diocese); the
 * lists hold the vicariates and priests of the diocese. Cancel and a saved form return to the Parish page.
 */
export default function ParishFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/parish')
  const detail = useParishProfile()
  const options = useParishProfileOptions(true)
  const savedLogo = useParishLogo(detail.data?.parish.hasLogo)
  const savedLogoUrl = useObjectUrl(savedLogo.data)
  const update = useUpdateParishProfile()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const countries = options.data?.countries
  const stateRequired = useCallback((countryId: string) => countries?.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false, [countries])
  const schema = useMemo(() => parishProfileSchema(stateRequired), [stateRequired])
  const { control, handleSubmit, setValue, formState: { isSubmitting, isDirty } } = useForm<ParishProfileFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyParishProfile(),
    values: detail.data ? toFormValues(detail.data.parish, detail.data.clergy) : undefined,
  })
  const [name, countryId, stateId, logo, removeLogo] = useWatch({ control, name: ['name', 'countryId', 'stateId', 'logo', 'removeLogo'] })

  const hasStates = stateRequired(countryId)
  const allStates = options.data?.states
  const countryStates = useMemo(() => (allStates ?? []).filter((item) => idToText(item.countryId) === countryId), [allStates, countryId])
  const vicariates = useMemo(() => (options.data?.vicariates ?? []).map((item) => ({ value: idToText(item.id), label: item.name })), [options.data])
  const pastors = useMemo(() => (options.data?.pastors ?? []).map((item) => ({ value: idToText(item.id), label: item.name })), [options.data])
  const clergy = useMemo(() => (options.data?.clergy ?? []).map((item) => ({ value: idToText(item.id), label: item.name })), [options.data])
  const newLogoUrl = useObjectUrl(logo[0])
  const shownLogoUrl = newLogoUrl ?? (removeLogo ? undefined : savedLogoUrl)
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const goToParish = () => { void navigate('/parish') }
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  //#endregion

  //#region Effects
  // A chosen state is cleared when the chosen country has no states or does not hold it (the country changed); nothing is judged before the lists are loaded.
  const stateIsStale = allStates !== undefined && (!hasStates || !countryStates.some((item) => idToText(item.stateId) === stateId))
  useClearStaleValue(stateIsStale, stateId !== '', clearState)
  //#endregion

  //#region Handlers
  const handleValid = async (values: ParishProfileFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await update.mutateAsync(toUpdateInput(values)))
      goToParish()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ParishProfileFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (detail.isLoading || options.isLoading) return <PageSpinner />
  if (detail.error || !detail.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(detail.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>

  const parish = detail.data.parish

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formParish" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information">
          <FormGrid cols={2}>
            <InputField id="txtParishCode" label="Id" value={parish.code} readOnly disabled placeholder="Enter id" helperText="The id cannot be changed." />
            <InputField id="txtDiocese" label="Diocese" value={parish.dioceseName} readOnly disabled placeholder="Enter diocese" helperText="The diocese cannot be changed." />
            <FormTextField control={control} id="txtParishName" name="name" label="Parish Name" required autoFocus placeholder="Enter parish name" maxLength={PARISH_PROFILE_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtPatron" name="patron" label="Patron" required placeholder="Enter patron" maxLength={PARISH_PROFILE_FIELD_LIMITS.patron} />
            <FormSelect control={control} id="ddlVicariate" name="vicariateId" label="Vicariate" placeholder="Select vicariate" options={vicariates} />
            <FormSelect control={control} id="ddlPastor" name="pastorId" label="Parish Priest" placeholder="Select parish priest" options={pastors} />
            <FormTextField control={control} id="dtpStartDate" name="startedOn" label="Start Date" type="date" required placeholder="Select start date" max={today} />
            <FormTextField control={control} id="dtpEstablishmentDate" name="establishedOn" label="Establishment Date" type="date" required placeholder="Select establishment date" max={today} />
          </FormGrid>
          <FormGrid cols={3}>
            <FormMultiSelect control={control} id="ddlPastors" name="pastorIds" label="Pastors" placeholder="Select pastors" options={pastors} />
            <FormMultiSelect control={control} id="ddlAssociatePastors" name="associatePastorIds" label="Associate Pastors" placeholder="Select associate pastors" options={clergy} />
            <FormMultiSelect control={control} id="ddlAssistantPastors" name="assistantPastorIds" label="Assistant Pastors" placeholder="Select assistant pastors" options={clergy} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionLogo" title="Parish Logo">
          <Stack gap={2}>
            <FormFileDropzone control={control} id="fileParishLogo" name="logo" label="Upload Parish Logo" extensions={PARISH_PROFILE_FILE_LIMITS.extensions} maxSizeMb={PARISH_PROFILE_FILE_LIMITS.maxSizeMb} preview={<Avatar name={name.trim() || 'Parish'} src={shownLogoUrl} size="lg" />} />
            <Show when={parish.hasLogo && logo.length === 0}>
              <Button startIcon={<Icon as={removeLogo ? Undo2 : Trash2} />} id="btnRemoveParishLogo" variant="outline" onClick={() => { setValue('removeLogo', !removeLogo, { shouldDirty: true }) }}>{removeLogo ? 'Keep Logo' : 'Remove Logo'}</Button>
            </Show>
          </Stack>
        </FormSection>

        <FormSection id="sectionContactDetails" title="Contact Details">
          <FormGrid cols={4}>
            <FormAddressLines control={control} id="txtaAddress" name1="addressLine1" name2="addressLine2" label="Address" required maxLength={PARISH_PROFILE_FIELD_LIMITS.address} />
            <FormTextField control={control} id="txtCity" name="city" label="City" required placeholder="Enter city" maxLength={PARISH_PROFILE_FIELD_LIMITS.city} />
            <FormSelect control={control} id="ddlCountry" name="countryId" label="Country" required clearable={false} placeholder="Select country" options={(countries ?? []).map((country) => ({ value: idToText(country.countryId), label: country.countryName }))} />
            <Show when={hasStates}>
              <FormSelect control={control} id="ddlState" name="stateId" label="State" required clearable={false} placeholder="Select state" options={countryStates.map((item) => ({ value: idToText(item.stateId), label: item.stateName }))} />
            </Show>
            <FormTextField control={control} id="txtZipCode" name="zipCode" label="Zip Code" required placeholder="Enter zip code" maxLength={PARISH_PROFILE_FIELD_LIMITS.zip} />
            <FormTextField control={control} id="txtLandmark" name="landmark" label="Landmark" placeholder="Enter landmark" maxLength={PARISH_PROFILE_FIELD_LIMITS.landmark} />
            <FormTextField control={control} id="txtMobileNumber" name="mobile" label="Mobile Number" type="tel" required placeholder="Enter mobile number" maxLength={PARISH_PROFILE_FIELD_LIMITS.phone} />
            <FormTextField control={control} id="txtLandline" name="landline" label="Phone (Landline)" type="tel" placeholder="Enter phone (landline)" maxLength={PARISH_PROFILE_FIELD_LIMITS.phone} />
            <FormTextField control={control} id="txtParishEmail" name="email" label="Email" type="email" required placeholder="Enter email" maxLength={PARISH_PROFILE_FIELD_LIMITS.email} autoComplete="off" />
            <FormTextField control={control} id="txtWebsite" name="website" label="Website" type="url" placeholder="Enter website" maxLength={PARISH_PROFILE_FIELD_LIMITS.website} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionHistory" title="History And Notes">
          <FormGrid>
            <FormSpan>
              <FormRichTextEditor control={control} id="txtaHistory" name="history" label="History" placeholder="Enter history" minHeight={160} />
            </FormSpan>
            <FormSpan>
              <FormTextarea control={control} id="txtaNotes" name="notes" label="Notes" placeholder="Enter notes" rows={3} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveParish" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelParish" variant="outline" onClick={goToParish} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
