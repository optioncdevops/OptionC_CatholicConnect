import { useCallback, useMemo, useState } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextField, FormAddressLines } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, PageSpinner } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { toCurrencyOptions, useUnsavedChangesGuard } from '@modules/event-context'
import { useOrganizationProfileOptions, useSaveOrganizationProfile } from '../../hooks/useOrganizationProfile'
import type { OrganizationProfileDetail, OrganizationProfileFormValues } from '../../types/OrganizationProfile.types'
import { countryHasStates, toCountryOptions, toFormValues, toInput, toLookupOptions, toStateOptions } from '../../utils/organizationProfileUtils'
import { ORGANIZATION_PROFILE_FIELD_LIMITS, SOCIAL_LINK_HINT, organizationProfileSchema } from '../../validators/OrganizationProfile.validator'

export interface OrganizationProfileFormProps {
  profile: OrganizationProfileDetail
  /** False for a Read Only role: every field is read only and there is no Save. */
  canWrite: boolean
  /** The title of the page: the title of every toast and of the alerts (rule F-11). */
  pageTitle: string
}

/**
 * The organization profile form. Country and State are dependent selects: the states of the chosen country come from the API (the options call
 * takes the country), the State select shows only for a country that has states and then is required, and a state that does not belong to a newly
 * chosen country is cleared. Cancel puts back the stored values.
 */
export function OrganizationProfileForm({ profile, canWrite, pageTitle }: OrganizationProfileFormProps) {
  //#region Hooks
  const save = useSaveOrganizationProfile()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const stored = useMemo(() => toFormValues(profile), [profile])
  const [countryIdText, setCountryIdText] = useState(stored.countryId)
  const options = useOrganizationProfileOptions(toPositiveInt(countryIdText))
  const countries = options.data?.countries
  const hasStates = useCallback((countryId: string) => countryHasStates(countries, countryId), [countries])
  const schema = useMemo(() => organizationProfileSchema(hasStates), [hasStates])
  const { control, handleSubmit, reset, setValue, formState: { isSubmitting, isDirty } } = useForm<OrganizationProfileFormValues>({
    resolver: zodResolver(schema),
    defaultValues: stored,
  })
  const guard = useUnsavedChangesGuard(isDirty, () => { reset(stored) })
  const [countryId, stateId] = useWatch({ control, name: ['countryId', 'stateId'] })
  //#endregion

  //#region Functions
  const stateShown = hasStates(countryId)
  const states = options.data?.states
  const waitingForStates = options.isPlaceholderData
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  //#endregion

  //#region Effects
  // The query follows the chosen country; a chosen state is cleared when the country has no states or the loaded states do not hold it (nothing is judged while the lists reload).
  if (countryId !== countryIdText) setCountryIdText(countryId)
  const stateIsStale = !waitingForStates && states !== undefined && (!stateShown || !toStateOptions(states).some((option) => option.value === stateId))
  useClearStaleValue(stateIsStale, stateId !== '', clearState)
  //#endregion

  //#region Handlers
  const onValid = async (values: OrganizationProfileFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toInput(values, hasStates(values.countryId))))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<OrganizationProfileFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (options.isLoading) return <PageSpinner />
  if (options.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(options.error)}</Alert>

  return (
    <Form id="formOrganizationProfile" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtOrganizationProfileRequiredNote" />
      <FormSection id="sectionOrganization" title="Organization">
        <FormGrid cols={1}>
          <FormTextField control={control} id="txtOrganizationName" name="organizationName" label="Organization Name" required autoFocus placeholder="Enter organization name" maxLength={ORGANIZATION_PROFILE_FIELD_LIMITS.organizationName} disabled={!canWrite} autoComplete="off" />
          </FormGrid>
        <FormGrid cols={2}>
          <FormSelect control={control} id="ddlIndustry" name="industryId" label="Industry" placeholder="Select industry" options={toLookupOptions(options.data?.industries)} disabled={!canWrite} />
          <FormSelect control={control} id="ddlBusinessType" name="businessTypeId" label="Business Type" placeholder="Select business type" options={toLookupOptions(options.data?.businessTypes)} disabled={!canWrite} />
          <FormSelect control={control} id="ddlOrganizationCurrency" name="currencyCode" label="Default Currency" placeholder="Select currency" options={toCurrencyOptions(options.data?.currencies)} disabled={!canWrite} hint="A new event starts with this currency; each event can use another." />
        </FormGrid>
      </FormSection>

      <FormSection id="sectionOrganizationAddress" title="Address">
        <FormGrid cols={4}>
          <FormAddressLines control={control} id="txtaAddress" name1="addressLine1" name2="addressLine2" label="Address" maxLength={ORGANIZATION_PROFILE_FIELD_LIMITS.address} disabled={!canWrite} />
          <FormTextField control={control} id="txtCity" name="city" label="City" placeholder="Enter city" maxLength={ORGANIZATION_PROFILE_FIELD_LIMITS.city} disabled={!canWrite} />
          <FormSelect control={control} id="ddlCountry" name="countryId" label="Country" required clearable={false} placeholder="Select country" options={toCountryOptions(countries)} disabled={!canWrite} />
          <Show when={stateShown}>
            <FormSelect control={control} id="ddlState" name="stateId" label="State" required clearable={false} placeholder="Select state" options={waitingForStates ? [] : toStateOptions(states)} loading={waitingForStates} disabled={!canWrite} />
          </Show>
          <FormTextField control={control} id="txtZipCode" name="zipCode" label="Zip Code" placeholder="Enter zip code" maxLength={ORGANIZATION_PROFILE_FIELD_LIMITS.zip} disabled={!canWrite} />
        </FormGrid>
      </FormSection>

      <FormSection id="sectionOrganizationContact" title="Contact Details">
        <FormGrid>
          <FormTextField control={control} id="txtPhone" name="phone" label="Phone" type="tel" required placeholder="Enter phone" maxLength={ORGANIZATION_PROFILE_FIELD_LIMITS.phone} disabled={!canWrite} />
          <FormTextField control={control} id="txtOrganizationEmail" name="email" label="Email" type="email" required placeholder="Enter email" maxLength={ORGANIZATION_PROFILE_FIELD_LIMITS.email} disabled={!canWrite} autoComplete="off" />
          <FormTextField control={control} id="txtWebAddress" name="webAddress" label="Web Address" type="url" placeholder="Enter web address" hint="Starts with http:// or https://." maxLength={ORGANIZATION_PROFILE_FIELD_LIMITS.link} disabled={!canWrite} />
        </FormGrid>
      </FormSection>

      <FormSection id="sectionOrganizationSocial" title="Social Media">
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtTwitter" name="twitter" label="X / Twitter" placeholder="Enter X link or handle" hint={SOCIAL_LINK_HINT} maxLength={ORGANIZATION_PROFILE_FIELD_LIMITS.link} disabled={!canWrite} />
          <FormTextField control={control} id="txtFacebook" name="facebook" label="Facebook" placeholder="Enter Facebook link or handle" hint={SOCIAL_LINK_HINT} maxLength={ORGANIZATION_PROFILE_FIELD_LIMITS.link} disabled={!canWrite} />
        </FormGrid>
      </FormSection>

      <FormActions>
        <Show when={canWrite}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveOrganizationProfile" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelOrganizationProfile" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <ConfirmDialog id="dlgDiscardOrganizationProfile" {...guard.dialogProps} />
    </Form>
  )
  //#endregion
}
