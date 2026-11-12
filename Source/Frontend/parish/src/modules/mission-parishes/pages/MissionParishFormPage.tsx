import { useCallback, useMemo, useState } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/form'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useCreateMissionParish, useMissionParish, useMissionParishOptions, useUpdateMissionParish } from '../hooks/useMissionParishes'
import type { MissionParishFormValues } from '../types/MissionParish.types'
import { emptyMissionParish, missionParishIdFromState, toFormValues, toInput, toUpdateInput } from '../utils/missionParishUtils'
import { MISSION_PARISH_FIELD_LIMITS, missionParishSchema } from '../validators/MissionParish.validator'

const PAGE_TITLE = 'Mission Parish Details'

/**
 * Add (`/add-mission-parish`) and edit (`/edit-mission-parish`, the id in `location.state`) a mission parish of the signed-in user's parish. The Id
 * is typed on an add only when the diocese does not generate codes, and never changes afterwards; a new form starts with the main parish's
 * country and state. Cancel and a saved form return to the list.
 */
export default function MissionParishFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess('/mission-parishes')
  const isEdit = location.pathname === '/edit-mission-parish'
  const id = isEdit ? missionParishIdFromState(location.state) : undefined
  const existing = useMissionParish(id)
  const options = useMissionParishOptions()
  const create = useCreateMissionParish()
  const update = useUpdateMissionParish()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const setting = options.data?.setting
  const codeShown = !isEdit && setting !== undefined && !setting.isAutoCode
  const countries = options.data?.countries
  const stateRequired = useCallback((countryId: string) => countries?.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false, [countries])
  const schema = useMemo(() => missionParishSchema(codeShown, stateRequired), [codeShown, stateRequired])
  const stored = useMemo(() => (isEdit ? (existing.data ? toFormValues(existing.data) : undefined) : (setting ? emptyMissionParish(setting) : undefined)), [isEdit, existing.data, setting])
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<MissionParishFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyMissionParish(),
    values: stored,
  })
  const [countryId, stateId] = useWatch({ control, name: ['countryId', 'stateId'] })

  const hasStates = stateRequired(countryId)
  const allStates = options.data?.states
  const countryStates = useMemo(() => (allStates ?? []).filter((item) => idToText(item.countryId) === countryId), [allStates, countryId])
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const goToList = () => { void navigate('/mission-parishes') }
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  //#endregion

  //#region Effects
  // A chosen state is cleared when the chosen country has no states or does not hold it (the country changed); nothing is judged before the lists are loaded.
  const stateIsStale = allStates !== undefined && (!hasStates || !countryStates.some((item) => idToText(item.stateId) === stateId))
  useClearStaleValue(stateIsStale, stateId !== '', clearState)
  //#endregion

  //#region Handlers
  const handleValid = async (values: MissionParishFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, id === undefined ? await create.mutateAsync(toInput(values)) : await update.mutateAsync(toUpdateInput(id, values)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<MissionParishFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors).join(' '))
  }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to="/mission-parishes" replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formMissionParish" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information">
          <FormGrid>
            <Show when={codeShown || isEdit}>
              <FormTextField control={control} id="txtMissionParishCode" name="code" label="Id" required={codeShown} disabled={isEdit} placeholder="Enter id" maxLength={MISSION_PARISH_FIELD_LIMITS.code} hint={isEdit ? 'The id cannot be changed.' : undefined} />
            </Show>
            <FormTextField control={control} id="txtMissionParishName" name="name" label="Mission Parish Name" required autoFocus placeholder="Enter mission parish name" maxLength={MISSION_PARISH_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtPatron" name="patron" label="Patron" required placeholder="Enter patron" maxLength={MISSION_PARISH_FIELD_LIMITS.patron} />
            <FormTextField control={control} id="dtpStartDate" name="startedOn" label="Start Date" type="date" required placeholder="Select start date" max={today} />
            <FormTextField control={control} id="dtpEstablishmentDate" name="establishedOn" label="Establishment Date" type="date" required placeholder="Select establishment date" max={today} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionContactDetails" title="Contact Details">
          <FormGrid>
            <FormTextField control={control} id="txtAddressLine1" name="addressLine1" label="Address Line 1" required placeholder="Enter address line 1" maxLength={MISSION_PARISH_FIELD_LIMITS.address} />
            <FormTextField control={control} id="txtAddressLine2" name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={MISSION_PARISH_FIELD_LIMITS.address} />
            <FormTextField control={control} id="txtCity" name="city" label="City" required placeholder="Enter city" maxLength={MISSION_PARISH_FIELD_LIMITS.city} />
            <FormSelect control={control} id="ddlCountry" name="countryId" label="Country" required clearable={false} placeholder="Select country" options={(countries ?? []).map((country) => ({ value: idToText(country.countryId), label: country.countryName }))} />
            <Show when={hasStates}>
              <FormSelect control={control} id="ddlState" name="stateId" label="State" required clearable={false} placeholder="Select state" options={countryStates.map((item) => ({ value: idToText(item.stateId), label: item.stateName }))} />
            </Show>
            <FormTextField control={control} id="txtZipCode" name="zipCode" label="Zip Code" required placeholder="Enter zip code" maxLength={MISSION_PARISH_FIELD_LIMITS.zip} />
            <FormTextField control={control} id="txtMobileNumber" name="mobile" label="Mobile Number" type="tel" required placeholder="Enter mobile number" maxLength={MISSION_PARISH_FIELD_LIMITS.phone} />
            <FormTextField control={control} id="txtLandline" name="landline" label="Phone (Landline)" type="tel" placeholder="Enter phone (landline)" maxLength={MISSION_PARISH_FIELD_LIMITS.phone} />
            <FormTextField control={control} id="txtMissionParishEmail" name="email" label="Email" type="email" required placeholder="Enter email" maxLength={MISSION_PARISH_FIELD_LIMITS.email} autoComplete="off" />
            <FormTextField control={control} id="txtWebsite" name="website" label="Website" type="url" placeholder="Enter website" maxLength={MISSION_PARISH_FIELD_LIMITS.website} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionHistory" title="History And Notes">
          <FormGrid>
            <FormSpan>
              <FormTextarea control={control} id="txtaHistory" name="history" label="History" placeholder="Enter history" rows={4} />
            </FormSpan>
            <FormSpan>
              <FormTextarea control={control} id="txtaNotes" name="notes" label="Notes" placeholder="Enter notes" rows={3} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormActions>
          <Button startIcon={<Icon as={X} />} id="btnCancelMissionParish" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveMissionParish" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
