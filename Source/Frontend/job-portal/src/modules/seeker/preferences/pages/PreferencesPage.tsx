import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormMultiSelect, FormSection, FormSwitch } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { usePreferences, useSavePreferences } from '../hooks/usePreferences'
import type { PreferencesFormValues } from '../types/Preference.types'
import { emptyPreferences, lookupOptions, toPreferencesFormValues, toPreferencesInput } from '../utils/preferenceUtils'
import { PREFERENCE_HINTS, preferencesSchema } from '../validators/Preference.validator'
import { PreferencePlacesPicker } from './partials/PreferencePlacesPicker'

const PAGE_TITLE = 'Job Preferences'

/**
 * Job Preferences (`/preferences`, Job Seekers only): the employment and workplace types the seeker wants, up to five Places I Would Work (searched on the
 * server per kind) and Open to Work, which only an adult account can turn on (for a minor the switch is off and disabled, with the reason). Save sends the
 * whole set. The router's seeker guard sends a poster to the dashboard (the API refuses them with a 403 anyway).
 */
export default function PreferencesPage() {
  //#region Hooks
  const navigate = useNavigate()
  const preferences = usePreferences()
  const save = useSavePreferences()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const isAdult = preferences.data?.isAdult ?? false
  //#endregion

  //#region Form
  const values = useMemo(() => (preferences.data ? toPreferencesFormValues(preferences.data) : undefined), [preferences.data])
  const resolver = useMemo(() => zodResolver(preferencesSchema(isAdult)), [isAdult])
  const { control, handleSubmit, reset, setValue, formState: { isSubmitting, isDirty } } = useForm<PreferencesFormValues>({ resolver, defaultValues: emptyPreferences(), values, resetOptions: { keepDirtyValues: true } })
  //#endregion

  //#region Functions
  const employmentTypes = useMemo(() => lookupOptions(preferences.data?.options.employmentTypes ?? []), [preferences.data])
  const workplaceTypes = useMemo(() => lookupOptions(preferences.data?.options.workplaceTypes ?? []), [preferences.data])
  //#endregion

  //#region Handlers
  const handleValid = async (v: PreferencesFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toPreferencesInput(v, isAdult)))
      reset(v)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<PreferencesFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (preferences.isLoading) return <PageSpinner />
  if (preferences.error || !preferences.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(preferences.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formPreferences" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting}>
        <FormSection id="sectionPreferenceTypes" title="Kind Of Work">
          <FormGrid cols={3}>
            <FormMultiSelect control={control} id="ddlPreferenceEmploymentTypes" name="employmentTypeIds" label="Employment Types" placeholder="Select employment types" options={employmentTypes} />
            <FormMultiSelect control={control} id="ddlPreferenceWorkplaceTypes" name="workplaceTypeIds" label="Workplace Types" placeholder="Select workplace types" options={workplaceTypes} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionPreferencePlaces" title="Places I Would Work" description={PREFERENCE_HINTS.places}>
          <PreferencePlacesPicker control={control} setValue={setValue} pageTitle={PAGE_TITLE} busy={isSubmitting} />
        </FormSection>
        <FormSection id="sectionPreferenceOpenToWork" title="Open To Work">
          <FormSwitch control={control} id="chkOpenToWork" name="openToWork" label="Open To Work" description={PREFERENCE_HINTS.openToWork} disabled={!isAdult} />
          <Show when={!isAdult}>
            <Alert tone="info" title="Open To Work">{PREFERENCE_HINTS.openToWorkMinor}</Alert>
          </Show>
        </FormSection>
        <FormActions>
          <Button startIcon={<Icon as={Save} />} id="btnSavePreferences" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelPreferences" variant="outline" onClick={() => { void navigate('/') }} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
