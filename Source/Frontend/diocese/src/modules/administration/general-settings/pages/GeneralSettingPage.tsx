import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRadioGroup, FormRequiredNote, FormSection, FormTextField } from '@app/components/formControls'
import { Grid, PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useDioceseSetting, useLogoImage, useSaveDioceseSetting, useSignatureImage, useUploadLogo, useUploadSignature } from '../hooks/useGeneralSettings'
import type { DioceseSettingFormValues } from '../types/GeneralSetting.types'
import { CODE_FORMAT_OPTIONS, GENERAL_SETTING_PATHS, emptyDioceseSetting, toFormValues, toInput } from '../utils/generalSettingUtils'
import { GENERAL_SETTING_FIELD_LIMITS, dioceseSettingSchema } from '../validators/GeneralSetting.validator'
import { BannerImagesCard } from './partials/BannerImagesCard'
import { DioceseImageCard } from './partials/DioceseImageCard'
import { TimeZoneCard } from './partials/TimeZoneCard'

const PAGE_TITLE = 'General Settings'

/**
 * General Settings (legacy `/Settings`): the Prefix Settings of the diocese (automatic ids built from the Vicariate, Parish, Mission Parish and Staff prefixes,
 * or ids typed by hand), the Google Calendar fields (saved and shown, the integration is deferred), the diocese logo, the digital signature and the Banner
 * Images. The form saves the settings; each image is uploaded in its card. A Read Only role sees the values and no Save or upload.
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
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isDirty, isSubmitting } } = useForm<DioceseSettingFormValues>({
    resolver: zodResolver(dioceseSettingSchema),
    defaultValues: emptyDioceseSetting(),
    values: detail.data ? toFormValues(detail.data.setting) : undefined,
  })
  const codeFormat = useWatch({ control, name: 'codeFormat' })
  const automatic = codeFormat === 'automatic'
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
      {/* One panel for the page (the title band at its top): the settings form with Save and Cancel right under it, then Time Zone, the logo and signature side by side and the banners, each an inner card with its action centred in its footer. */}
      <PagePanel>
        <Form id="formGeneralSetting" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
          <FormSection id="sectionPrefixSettings" level="secondary" title="Prefix Settings">
            <Alert tone="info" title="Id Format">
              Enter the prefix of each id, for example VIC for ids like VIC00001: the number is added when a vicariate, parish, cluster or staff member is created. Choose Enter Manually to type every id yourself.
            </Alert>
            <FormRadioGroup id="rdoCodeFormat" control={control} name="codeFormat" legend="Id Format" inline options={[...CODE_FORMAT_OPTIONS]} />
            <Show when={automatic}>
              <FormRequiredNote id="txtRequiredNote" />
              <FormGrid cols={2}>
                <FormTextField id="txtVicariatePrefix" control={control} name="vicariatePrefix" label="Vicariate Id Prefix" required placeholder="Enter vicariate id prefix" maxLength={GENERAL_SETTING_FIELD_LIMITS.prefix} />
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
          <Show when={access.canWrite}>
            <FormActions variant="footer">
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
            canWrite={access.canWrite}
            uploading={uploadLogo.isPending}
            onUpload={(file) => uploadLogo.mutateAsync(file)}
            pageTitle={PAGE_TITLE}
          />
          <DioceseImageCard
            title="Digital Signature"
            idStem="Signature"
            image={signature.data}
            loading={signature.isLoading}
            canWrite={access.canWrite}
            uploading={uploadSignature.isPending}
            onUpload={(file) => uploadSignature.mutateAsync(file)}
            pageTitle={PAGE_TITLE}
          />
        </Grid>
        <BannerImagesCard banners={detail.data?.banners ?? []} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
