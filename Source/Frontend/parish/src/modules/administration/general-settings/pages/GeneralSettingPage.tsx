import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRadioGroup, FormSection, FormSwitch, FormTextField } from '@app/components/formControls'
import { PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Button, PageSpinner, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useParishSetting, useSaveParishSetting } from '../hooks/useGeneralSettings'
import type { ParishSettingFormValues } from '../types/GeneralSetting.types'
import { CODE_FORMAT_OPTIONS, emptyParishSetting, toFormValues, toInput } from '../utils/generalSettingUtils'
import { GENERAL_SETTING_FIELD_LIMITS, parishSettingSchema } from '../validators/GeneralSetting.validator'
import { MattMoneySettingsCard } from '@modules/virtual-store'
import { BannerImagesCard } from './partials/BannerImagesCard'

const PAGE_TITLE = 'General Settings'

/**
 * General Settings (legacy `/general-settings`): the Prefix Settings of the parish (automatic ids built from what the Family, Member, Staff and six register
 * ids start with, all optional since 2026-12-11, or ids typed by hand), the Member Portal switches (script 885: what the Head of Family and a member
 * may update themselves; off makes those pages read only) and the Banner Images. The form saves the settings; the banners are
 * uploaded and deleted one by one in their card. A Read Only role sees the values and no Save, upload or delete.
 */
export default function GeneralSettingPage() {
  //#region Hooks
  const access = useFeatureAccess('/general-settings')
  const detail = useParishSetting()
  const save = useSaveParishSetting()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting, isDirty } } = useForm<ParishSettingFormValues>({
    resolver: zodResolver(parishSettingSchema),
    defaultValues: emptyParishSetting(),
    values: detail.data ? toFormValues(detail.data.setting) : undefined,
  })
  const codeFormat = useWatch({ control, name: 'codeFormat' })
  const automatic = codeFormat === 'automatic'
  //#endregion

  //#region Handlers
  const handleValid = async (values: ParishSettingFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toInput(values)))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ParishSettingFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const handleCancel = () => {
    setFormError(undefined)
    reset(detail.data ? toFormValues(detail.data.setting) : emptyParishSetting())
  }
  //#endregion

  //#region Render
  if (detail.isLoading) return <PageSpinner />
  if (detail.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(detail.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description={detail.data?.setting.parishName} />
      <PagePanel>
        <Form id="formGeneralSetting" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
          <FormSection id="sectionPrefixSettings" level="secondary" title="Prefix Settings">
            <Alert tone="info" title="Id Format">
              Enter the letters each id starts with, for example PAR for ids like PAR1, PAR2 and so on: the number is added when a profile or a register entry is created. Leave a field empty for ids that are numbers only. Choose Enter Manually to type every id yourself.
            </Alert>
            <FormRadioGroup id="rdoCodeFormat" control={control} name="codeFormat" legend="Id Format" inline autoFocus options={[...CODE_FORMAT_OPTIONS]} />
            <Show when={automatic}>
              <FormGrid cols={3}>
                <FormTextField id="txtFamilyPrefix" control={control} name="familyCodePrefix" label="Family Id Starts With" placeholder="Enter what family ids start with" maxLength={GENERAL_SETTING_FIELD_LIMITS.profilePrefix} />
                <FormTextField id="txtMemberPrefix" control={control} name="memberCodePrefix" label="Member Id Starts With" placeholder="Enter what member ids start with" maxLength={GENERAL_SETTING_FIELD_LIMITS.profilePrefix} />
                <FormTextField id="txtStaffPrefix" control={control} name="staffCodePrefix" label="Staff Id Starts With" placeholder="Enter what staff ids start with" maxLength={GENERAL_SETTING_FIELD_LIMITS.profilePrefix} />
              </FormGrid>
              <FormGrid cols={3}>
                <FormTextField id="txtBaptismPrefix" control={control} name="baptismCodePrefix" label="Baptism Id Starts With" placeholder="Enter what baptism ids start with" maxLength={GENERAL_SETTING_FIELD_LIMITS.registerPrefix} />
                <FormTextField id="txtEucharistPrefix" control={control} name="eucharistCodePrefix" label="Eucharist Id Starts With" placeholder="Enter what eucharist ids start with" maxLength={GENERAL_SETTING_FIELD_LIMITS.registerPrefix} />
                <FormTextField id="txtConfirmationPrefix" control={control} name="confirmationCodePrefix" label="Confirmation Id Starts With" placeholder="Enter what confirmation ids start with" maxLength={GENERAL_SETTING_FIELD_LIMITS.registerPrefix} />
                <FormTextField id="txtMatrimonyPrefix" control={control} name="matrimonyCodePrefix" label="Matrimony Id Starts With" placeholder="Enter what matrimony ids start with" maxLength={GENERAL_SETTING_FIELD_LIMITS.registerPrefix} />
                <FormTextField id="txtAnointingPrefix" control={control} name="anointingCodePrefix" label="Anointing Of The Sick Id Starts With" placeholder="Enter what anointing of the sick ids start with" maxLength={GENERAL_SETTING_FIELD_LIMITS.registerPrefix} />
                <FormTextField id="txtBereavementPrefix" control={control} name="bereavementCodePrefix" label="Bereavement Id Starts With" placeholder="Enter what bereavement ids start with" maxLength={GENERAL_SETTING_FIELD_LIMITS.registerPrefix} />
              </FormGrid>
            </Show>
          </FormSection>
          <FormSection id="sectionMemberPortal" level="secondary" title="Member Portal" description="What members may change themselves in the Member Portal. When a switch is off, the page is read only and changes go through the parish office.">
            <FormSwitch id="chkAllowFamilyHeadUpdate" control={control} name="allowFamilyHeadUpdate" label="Allow Family Head To Update Family Info" description="The Head of Family may update the family's home phone, e-mail, address and mailing address from Family Profile." disabled={!access.canWrite} />
            <FormSwitch id="chkAllowMemberContactUpdate" control={control} name="allowMemberContactUpdate" label="Allow Member To Update Contact" description="A member may update their own mobile number, e-mail and photo from My Profile." disabled={!access.canWrite} />
          </FormSection>
          <Show when={access.canWrite}>
            <FormActions variant="footer">
              <Button startIcon={<Icon as={Save} />} id="btnSaveSetting" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
              <Button startIcon={<Icon as={X} />} id="btnCancelSetting" variant="outline" onClick={handleCancel} disabled={isSubmitting}>Cancel</Button>
            </FormActions>
          </Show>
        </Form>
        <BannerImagesCard banners={detail.data?.banners ?? []} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
        <MattMoneySettingsCard pageTitle={PAGE_TITLE} />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
