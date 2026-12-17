import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormTextField, RadioGroup, toDropdownOptions } from '@app/components/formControls'
import { Grid, PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, PageSpinner, SecondaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import {
  useDeleteLogo, useDeleteSignature, useDioceseSetting, useLogoImage, useSaveDioceseSetting, useSignatureImage, useUploadLogo, useUploadSignature,
} from '../hooks/useGeneralSettings'
import type { CodeFormat, DioceseSettingFormValues } from '../types/GeneralSetting.types'
import { CODE_FORMAT_OPTIONS, GENERAL_SETTING_PATHS, codeFormatChangeMessage, emptyDioceseSetting, toCodeFormat, toFormValues, toInput } from '../utils/generalSettingUtils'
import { GENERAL_SETTING_FIELD_LIMITS, dioceseSettingSchema } from '../validators/GeneralSetting.validator'
import { BannerImagesCard } from './partials/BannerImagesCard'
import { DioceseImageCard } from './partials/DioceseImageCard'
import { TimeZoneCard } from './partials/TimeZoneCard'

const PAGE_TITLE = 'General Settings'

/**
 * General Settings (legacy `/Settings`): the Prefix Settings of the diocese (automatic ids built from the Vicariate, Parish, Mission Parish and Staff prefixes,
 * or ids typed by hand), the Google Calendar fields (saved and shown, the integration is deferred), the diocese logo, the digital signature and the Banner
 * Images. The form (its own card, with Save and Cancel in the card's footer) saves the id format and the Google Calendar fields; switching between Automated
 * Format and Enter Manually away from the saved format asks first. Each image is uploaded, or removed after a confirmation, in its card. A Read Only role sees
 * the values and no Save, upload or remove. The Google Calendar fields stay visible: they are saved and shown, only the connection is deferred.
 */
export default function GeneralSettingPage() {
  //#region Hooks
  const access = useFeatureAccess(GENERAL_SETTING_PATHS.settings)
  const detail = useDioceseSetting()
  const save = useSaveDioceseSetting()
  const logo = useLogoImage(detail.data?.setting.hasLogo === true)
  const signature = useSignatureImage(detail.data?.setting.hasSignature === true)
  const uploadLogo = useUploadLogo()
  const uploadSignature = useUploadSignature()
  const removeLogo = useDeleteLogo()
  const removeSignature = useDeleteSignature()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [pendingFormat, setPendingFormat] = useState<CodeFormat | null>(null)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, setValue, formState: { isDirty, isSubmitting } } = useForm<DioceseSettingFormValues>({
    resolver: zodResolver(dioceseSettingSchema),
    defaultValues: emptyDioceseSetting(),
    values: detail.data ? toFormValues(detail.data.setting) : undefined,
  })
  const codeFormat = useWatch({ control, name: 'codeFormat' })
  const automatic = codeFormat === 'automatic'
  //#endregion

  //#region Functions
  const savedFormat = detail.data ? toFormValues(detail.data.setting).codeFormat : undefined
  //#endregion

  //#region Handlers
  const handleValid = async (values: DioceseSettingFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toInput(values)))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<DioceseSettingFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  // Leaving the saved id format changes how every new id is made once saved, so it asks first; going back to the saved format does not.
  const chooseFormat = (value: string) => {
    const next = toCodeFormat(value)
    if (next === undefined || next === codeFormat) return
    if (savedFormat !== undefined && next !== savedFormat) setPendingFormat(next)
    else setValue('codeFormat', next, { shouldDirty: true })
  }

  const confirmFormat = () => {
    if (pendingFormat !== null) setValue('codeFormat', pendingFormat, { shouldDirty: true })
    setPendingFormat(null)
  }

  const handleCancel = () => {
    setFormError(undefined)
    reset(detail.data ? toFormValues(detail.data.setting) : emptyDioceseSetting())
  }
  //#endregion

  //#region Render
  if (detail.isLoading) return <PageSpinner />
  if (detail.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(detail.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      {/* One panel for the page (the title band at its top): the settings form in its own card with Save and Cancel in that card's footer, then Time Zone, the logo and signature side by side and the banners, each an inner card with its action centred in its footer. */}
      <PagePanel>
        <Form id="formGeneralSetting" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
          <SecondaryCard id="cardIdFormat" title="Id Format And Google Calendar" description="Save and Cancel at the bottom of this card apply to the id format, the prefixes and the Google Calendar fields.">
          <FormSection id="sectionPrefixSettings" level="secondary" title="Prefix Settings">
            <Alert tone="info" title="Id Format">
              Enter the prefix of each id (letters, digits and hyphens), for example VIC for ids like VIC00001: the number is added when a deanery, parish, cluster or staff member is created. Choose Enter Manually to type every id yourself.
            </Alert>
            <RadioGroup name="rdoCodeFormat" label="Id Format" direction="horizontal" options={toDropdownOptions(CODE_FORMAT_OPTIONS)} value={codeFormat} disabled={!access.canWrite} onValueChange={chooseFormat} />
            <Show when={automatic}>
              <FormRequiredNote id="txtRequiredNote" />
              <FormGrid cols={2}>
                <FormTextField id="txtVicariatePrefix" control={control} name="vicariatePrefix" label="Deanery Id Prefix" required placeholder="Enter deanery id prefix" maxLength={GENERAL_SETTING_FIELD_LIMITS.prefix} />
                <FormTextField id="txtParishPrefix" control={control} name="parishPrefix" label="Parish Id Prefix" required placeholder="Enter parish id prefix" maxLength={GENERAL_SETTING_FIELD_LIMITS.prefix} />
                <FormTextField id="txtMissionParishPrefix" control={control} name="missionParishPrefix" label="Cluster Id Prefix" required placeholder="Enter cluster id prefix" maxLength={GENERAL_SETTING_FIELD_LIMITS.prefix} />
                <FormTextField id="txtStaffPrefix" control={control} name="staffPrefix" label="Staff Id Prefix" required placeholder="Enter staff id prefix" maxLength={GENERAL_SETTING_FIELD_LIMITS.prefix} />
              </FormGrid>
            </Show>
          </FormSection>
          <FormSection id="sectionGoogleCalendar" level="secondary" title="Google Calendar" description="Saved and shown here; the connection to Google Calendar is not available yet.">
            <FormGrid cols={2}>
              <FormTextField id="txtGoogleCalendarId" control={control} name="googleCalendarId" label="Google Calendar Id" placeholder="Enter google calendar id" maxLength={GENERAL_SETTING_FIELD_LIMITS.googleCalendarId} disabled={!access.canWrite} />
              <FormTextField id="txtGoogleCalendarUrl" control={control} name="googleCalendarUrl" label="Google Calendar Url" placeholder="Enter google calendar url" maxLength={GENERAL_SETTING_FIELD_LIMITS.googleCalendarUrl} disabled={!access.canWrite} />
            </FormGrid>
          </FormSection>
          </SecondaryCard>
          <Show when={access.canWrite}>
            <FormActions>
              <Button startIcon={<Icon as={Save} />} id="btnSaveSetting" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
              <Button startIcon={<Icon as={X} />} id="btnCancelSetting" variant="outline" onClick={handleCancel} disabled={isSubmitting}>Cancel</Button>
            </FormActions>
          </Show>
        </Form>
        <TimeZoneCard canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
        <Grid cols={2}>
          <DioceseImageCard
            title="Diocese Logo"
            idStem="Logo"
            image={logo.data}
            loading={logo.isLoading}
            hasImage={detail.data?.setting.hasLogo === true}
            canWrite={access.canWrite}
            uploading={uploadLogo.isPending}
            removing={removeLogo.isPending}
            onUpload={(file) => uploadLogo.mutateAsync(file)}
            onRemove={() => removeLogo.mutateAsync()}
            pageTitle={PAGE_TITLE}
          />
          <DioceseImageCard
            title="Digital Signature"
            idStem="Signature"
            image={signature.data}
            loading={signature.isLoading}
            hasImage={detail.data?.setting.hasSignature === true}
            canWrite={access.canWrite}
            uploading={uploadSignature.isPending}
            removing={removeSignature.isPending}
            onUpload={(file) => uploadSignature.mutateAsync(file)}
            onRemove={() => removeSignature.mutateAsync()}
            pageTitle={PAGE_TITLE}
          />
        </Grid>
        <BannerImagesCard banners={detail.data?.banners ?? []} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
      </PagePanel>
      <ConfirmDialog
        id="dlgChangeIdFormat"
        open={pendingFormat !== null}
        title="Change Id Format?"
        message={codeFormatChangeMessage(pendingFormat)}
        confirmLabel="Change Format"
        tone="warning"
        onConfirm={confirmFormat}
        onCancel={() => { setPendingFormat(null) }}
      />
    </Stack>
  )
  //#endregion
}
