import { useState } from 'react'
import { CreditCard, Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSwitch, FormTextField } from '@app/components/form'
import { Fact, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDateTime } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { usePaymentSettings, useSavePaymentSettings } from '../hooks/usePaymentSettings'
import type { PaymentSettingsFormValues } from '../types/PaymentSettings.types'
import { PAYMENT_SETTINGS_PATHS, switchStateText, toPaymentSettingsForm, toPaymentSettingsInput } from '../utils/paymentSettingsUtils'
import { PAYMENT_SETTINGS_LIMITS, PAYMENT_SETTINGS_MESSAGES, paymentSettingsSchema } from '../validators/PaymentSettings.validator'

const PAGE_TITLE = 'Payment Settings'

/**
 * Payment Settings (`/payment-settings`, Admin, menu 225 under Settings): the organisation's MattMoney Organization Id, its Organization Key
 * and Application Key (both write-only: the page only says whether one is saved, an empty field keeps it) and the accepted methods, Accept
 * Credit Cards and Accept eCheck. Save sends them; the API checks the Organization Key with MattMoney and answers the message shown in the toast
 * (a key MattMoney refuses, an id of another organisation or incomplete settings are shown in the form). The typed keys are cleared after every
 * save. Cancel goes to the dashboard.
 */
export default function PaymentSettingsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PAYMENT_SETTINGS_PATHS.settings)
  const settings = usePaymentSettings()
  const save = useSavePaymentSettings()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<PaymentSettingsFormValues>({
    resolver: zodResolver(paymentSettingsSchema),
    defaultValues: toPaymentSettingsForm(undefined),
    values: settings.data ? toPaymentSettingsForm(settings.data) : undefined,
  })
  const isCardEnabled = useWatch({ control, name: 'isCardEnabled' })
  const isAchEnabled = useWatch({ control, name: 'isAchEnabled' })
  //#endregion

  //#region Handlers
  const handleValid = async (values: PaymentSettingsFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toPaymentSettingsInput(values)))
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
      setFormError(errorMessage(e))
    } finally {
      // The key was in the request only: clear the field and drop the mutation.
      setValue('orgKey', '')
      setValue('appKey', '')
      save.reset()
    }
  }

  const handleInvalid = (errors: FieldErrors<PaymentSettingsFormValues>) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) }

  const handleCancel = () => { void navigate(PAYMENT_SETTINGS_PATHS.dashboard) }
  //#endregion

  //#region Render
  if (settings.isLoading) return <PageSpinner />

  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={settings.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(settings.error)}</Alert>
      </Show>
      <Form id="formPaymentSettings" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionMattMoney" icon={<Icon as={CreditCard} />} title="MattMoney">
          <FormGrid cols={4}>
            <FormTextField
              id="txtProviderOrganizationId"
              control={control}
              name="providerOrganizationId"
              label="MattMoney Organization Id"
              inputFormat="integer"
              required
              autoFocus
              disabled={!access.canWrite}
              placeholder="Enter mattmoney organization id"
            />
            <FormTextField
              id="txtOrgKey"
              control={control}
              name="orgKey"
              label="Organization Key"
              type="password"
              autoComplete="new-password"
              maxLength={PAYMENT_SETTINGS_LIMITS.orgKey}
              disabled={!access.canWrite}
              hint={settings.data?.hasOrgKey ? PAYMENT_SETTINGS_MESSAGES.orgKeySaved : PAYMENT_SETTINGS_MESSAGES.orgKeyMissing}
              placeholder="Enter organization key"
            />
            <FormTextField
              id="txtAppKey"
              control={control}
              name="appKey"
              label="Application Key"
              type="password"
              autoComplete="new-password"
              maxLength={PAYMENT_SETTINGS_LIMITS.appKey}
              disabled={!access.canWrite}
              hint={settings.data?.hasAppKey ? PAYMENT_SETTINGS_MESSAGES.orgKeySaved : PAYMENT_SETTINGS_MESSAGES.orgKeyMissing}
              placeholder="Enter application key"
            />
            <FormSwitch id="chkAcceptCreditCards" field control={control} name="isCardEnabled" label="Accept Credit Cards" description={switchStateText(isCardEnabled)} disabled={!access.canWrite} />
            <FormSwitch id="chkAcceptECheck" field control={control} name="isAchEnabled" label="Accept eCheck" description={switchStateText(isAchEnabled)} disabled={!access.canWrite} />
          </FormGrid>
          <Show when={settings.data?.settingsUpdatedOn}>
            <Fact id="txtSettingsUpdatedOn" label="Last Updated" value={formatDateTime(settings.data?.settingsUpdatedOn)} />
          </Show>
        </FormSection>
        <FormActions>
          <Show when={access.canWrite}>
            <Button id="btnSavePaymentSettings" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
          </Show>
          <Button id="btnCancelPaymentSettings" variant="outline" startIcon={<Icon as={X} />} onClick={handleCancel}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
