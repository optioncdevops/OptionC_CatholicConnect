import { useCallback, useMemo, useState } from 'react'
import { Save, Trash2, Undo2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormAddressLines, FormFileDropzone, FormGrid, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Fact, Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Avatar, Button, Icon, PageSpinner } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useInstitutionLogo, useInstitutionProfile, useInstitutionProfileOptions, useUpdateInstitutionProfile } from '../hooks/useInstitutionProfile'
import type { InstitutionProfileFormValues } from '../types/InstitutionProfile.types'
import { emptyInstitutionProfile, institutionStatusText, ownerText, supportingParishesText, toInstitutionProfileFormValues, toInstitutionProfileInput } from '../utils/institutionProfileUtils'
import { INSTITUTION_PROFILE_FIELD_LIMITS, INSTITUTION_PROFILE_FILE_LIMITS, institutionProfileSchema } from '../validators/InstitutionProfile.validator'

const PAGE_TITLE = 'Institution Profile'

/**
 * Institution Profile (IN22, `Institution/*`, feature 2): the owner fields (name, code, type, owner, diocese, the parish it lies in, the supporting parishes, the dates and
 * the status) are shown read only, because only the owner (diocese, parish or congregation) changes them; the institution's own fields (address, contact details, motto,
 * vision, mission, logo) are edited here with Manage access. View access shows the form read only.
 */
export default function InstitutionProfilePage() {
  //#region Hooks
  const access = useFeatureAccess(PORTAL_PATHS.institutionProfile)
  const detail = useInstitutionProfile()
  const options = useInstitutionProfileOptions()
  const savedLogo = useInstitutionLogo(detail.data?.institution.hasLogo)
  const savedLogoUrl = useObjectUrl(savedLogo.data)
  const update = useUpdateInstitutionProfile()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const countries = options.data?.countries
  const stateRequired = useCallback((countryId: string) => countries?.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false, [countries])
  const schema = useMemo(() => institutionProfileSchema(stateRequired), [stateRequired])
  const { control, handleSubmit, setValue, reset, formState: { isSubmitting, isDirty } } = useForm<InstitutionProfileFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyInstitutionProfile(),
    values: detail.data ? toInstitutionProfileFormValues(detail.data.institution) : undefined,
  })
  const [countryId, stateId, logo, removeLogo] = useWatch({ control, name: ['countryId', 'stateId', 'logo', 'removeLogo'] })

  const hasStates = stateRequired(countryId)
  const allStates = options.data?.states
  const countryStates = useMemo(() => (allStates ?? []).filter((item) => idToText(item.countryId) === countryId), [allStates, countryId])
  const countryOptions = useMemo(() => (countries ?? []).map((country) => ({ value: idToText(country.countryId), label: country.countryName })), [countries])
  const stateOptions = useMemo(() => countryStates.map((item) => ({ value: idToText(item.stateId), label: item.stateName })), [countryStates])
  const newLogoUrl = useObjectUrl(logo[0])
  const shownLogoUrl = newLogoUrl ?? (removeLogo ? undefined : savedLogoUrl)
  //#endregion

  //#region Functions
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  //#endregion

  //#region Effects
  // A chosen state is cleared when the chosen country has no states or does not hold it (the country changed); nothing is judged before the lists are loaded.
  const stateIsStale = allStates !== undefined && (!hasStates || !countryStates.some((item) => idToText(item.stateId) === stateId))
  useClearStaleValue(stateIsStale, stateId !== '', clearState)
  //#endregion

  //#region Handlers
  const handleValid = async (values: InstitutionProfileFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await update.mutateAsync(toInstitutionProfileInput(values)))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<InstitutionProfileFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const handleCancel = () => {
    setFormError(undefined)
    reset(detail.data ? toInstitutionProfileFormValues(detail.data.institution) : emptyInstitutionProfile())
  }
  //#endregion

  //#region Render
  if (detail.isLoading || options.isLoading) return <PageSpinner />
  if (detail.error || !detail.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(detail.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>

  const institution = detail.data.institution

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description={institution.name} />
      <Form id="formInstitutionProfile" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormSection id="cardOwnerDetails" title="Owner Details" description="Set by the owner of the institution; contact the owner to change them.">
          <Grid cols={4}>
            <Fact id="txtInstitutionName" label="Name" value={institution.name} />
            <Fact id="txtInstitutionCode" label="Code" value={institution.code} />
            <Fact id="txtInstitutionType" label="Type" value={institution.institutionTypeName} />
            <Fact id="txtInstitutionOwner" label="Owner" value={ownerText(institution)} />
            <Fact id="txtInstitutionDiocese" label="Diocese" value={institution.dioceseName} />
            <Fact id="txtLocatedInParish" label="Located In Parish" value={institution.locatedInParishName} />
            <Fact id="txtSupportingParishes" label="Supporting Parishes" value={supportingParishesText(detail.data.supportingParishes)} />
            <Fact id="txtCatholicRecognitionDate" label="Catholic Recognition Date" value={formatDate(institution.catholicRecognitionOn)} />
            <Fact id="txtEstablishedOn" label="Established On" value={formatDate(institution.establishedOn)} />
            <Fact id="txtClosedOn" label="Closed On" value={formatDate(institution.closedOn)} />
            <Fact id="txtInstitutionStatus" label="Status" value={institutionStatusText(institution)} />
          </Grid>
        </FormSection>
        <FormSection id="sectionLogo" title="Logo">
          <Stack gap={2}>
            <FormFileDropzone control={control} id="fileInstitutionLogo" name="logo" label="Upload Logo" extensions={INSTITUTION_PROFILE_FILE_LIMITS.extensions} maxSizeMb={INSTITUTION_PROFILE_FILE_LIMITS.maxSizeMb} preview={<Avatar name={institution.name} src={shownLogoUrl} size="lg" />} />
            <Show when={institution.hasLogo && logo.length === 0 && access.canWrite}>
              <Button startIcon={<Icon as={removeLogo ? Undo2 : Trash2} />} id="btnRemoveInstitutionLogo" variant="outline" onClick={() => { setValue('removeLogo', !removeLogo, { shouldDirty: true }) }}>{removeLogo ? 'Keep Logo' : 'Remove Logo'}</Button>
            </Show>
          </Stack>
        </FormSection>

        <FormSection id="sectionContactDetails" title="Contact Details">
          <FormGrid cols={4}>
            <FormAddressLines control={control} id="txtaAddress" name1="addressLine1" name2="addressLine2" label="Address" maxLength={INSTITUTION_PROFILE_FIELD_LIMITS.address} />
            <FormTextField control={control} id="txtCity" name="city" label="City" autoFocus placeholder="Enter city" maxLength={INSTITUTION_PROFILE_FIELD_LIMITS.city} />
            <FormSelect control={control} id="ddlCountry" name="countryId" label="Country" placeholder="Select country" options={countryOptions} />
            <Show when={hasStates}>
              <FormSelect control={control} id="ddlState" name="stateId" label="State" required placeholder="Select state" options={stateOptions} />
            </Show>
            <FormTextField control={control} id="txtZipCode" name="zipCode" label="Zip Code" inputFormat="zip" placeholder="Enter zip code" maxLength={INSTITUTION_PROFILE_FIELD_LIMITS.zip} />
            <FormTextField control={control} id="txtPhone" name="phone" label="Phone" type="tel" inputFormat="phone" placeholder="Enter phone" maxLength={INSTITUTION_PROFILE_FIELD_LIMITS.phone} />
            <FormTextField control={control} id="txtEmail" name="email" label="Email" type="email" placeholder="Enter email" maxLength={INSTITUTION_PROFILE_FIELD_LIMITS.email} autoComplete="off" />
            <FormTextField control={control} id="txtWebsite" name="website" label="Website" type="url" placeholder="Enter website" maxLength={INSTITUTION_PROFILE_FIELD_LIMITS.website} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionMottoVisionMission" title="Motto, Vision And Mission">
          <FormGrid>
            <FormSpan>
              <FormTextField control={control} id="txtMotto" name="motto" label="Motto" placeholder="Enter motto" maxLength={INSTITUTION_PROFILE_FIELD_LIMITS.motto} />
            </FormSpan>
            <FormSpan>
              <FormTextarea control={control} id="txtaVision" name="vision" label="Vision" placeholder="Enter vision" rows={3} maxLength={INSTITUTION_PROFILE_FIELD_LIMITS.statement} />
            </FormSpan>
            <FormSpan>
              <FormTextarea control={control} id="txtaMission" name="mission" label="Mission" placeholder="Enter mission" rows={3} maxLength={INSTITUTION_PROFILE_FIELD_LIMITS.statement} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <Show when={access.canWrite}>
          <FormActions>
            <Button startIcon={<Icon as={Save} />} id="btnSaveInstitutionProfile" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
            <Button startIcon={<Icon as={X} />} id="btnCancelInstitutionProfile" variant="outline" onClick={handleCancel} disabled={isSubmitting}>Cancel</Button>
          </FormActions>
        </Show>
      </Form>
    </Stack>
  )
  //#endregion
}
