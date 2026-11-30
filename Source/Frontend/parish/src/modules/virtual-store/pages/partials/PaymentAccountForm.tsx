import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormSection, FormSwitch, FormTextField } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSavePaymentAccount } from '../../hooks/useStorePayment'
import type { StorePaymentAccountFormValues, StorePaymentSetting } from '../../types/StorePayment.types'
import { toPaymentAccountFormValues, toPaymentAccountInput } from '../../utils/storePaymentUtils'
import { STORE_PAYMENT_FIELD_LIMITS, storePaymentAccountSchema } from '../../validators/StorePayment.validator'
import { InfoTip } from './InfoTip'

export interface PaymentAccountFormProps {
  pageTitle: string
  /** The settings and account status read from the API (never the key). */
  setting: StorePaymentSetting
  /** True with Read/Write on the Store Online Payment feature (126): the account can be saved. */
  canWrite: boolean
}

/**
 * The Merchant Account of the parish with the payment provider: the organization id, the merchant key and the two switches the provider reports. The key is write-only: it is typed here, sent
 * once, and the box is cleared at once; it is never shown, stored or read back, and a blank key keeps the saved one. The status texts come from the API.
 */
export function PaymentAccountForm({ pageTitle, setting, canWrite }: PaymentAccountFormProps) {
  //#region Hooks
  const save = useSavePaymentAccount()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => toPaymentAccountFormValues(setting), [setting])
  const { control, handleSubmit, reset, formState: { isSubmitting, isDirty } } = useForm<StorePaymentAccountFormValues>({ resolver: zodResolver(storePaymentAccountSchema), defaultValues: values, values })
  //#endregion

  //#region Handlers
  const onValid = async (v: StorePaymentAccountFormValues) => {
    setFormError(undefined)
    try {
      const result = await save.mutateAsync(toPaymentAccountInput(v))
      reset({ ...v, orgKey: '' })
      notify.result(pageTitle, result)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StorePaymentAccountFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const cancel = () => { setFormError(undefined); reset(values) }
  //#endregion

  //#region Render
  const status = [setting.hasAccount ? 'Account Saved' : 'No Account Yet', setting.hasKey ? 'Key Saved' : 'No Key Saved', setting.isActive ? 'Account Active' : 'Account Not Active', setting.isCardEnabled ? 'Card Enabled' : 'Card Not Enabled', setting.canPay ? 'Ready To Take Payments' : 'Not Ready To Take Payments'].join(', ')
  return (
    <Form id="formPaymentAccount" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting} readOnly={!canWrite}>
      <FormSection id="sectionPaymentAccount" title="Merchant Account" description={`The account of the parish with the payment provider. Money from card payments goes to this account. The key is never shown again after you save it. Status: ${status}.`}>
        <Stack gap={4}>
          <Show when={setting.lastSettingsPushAt}>
            <Text id="txtPaymentAccountPush" tone="muted">{`Last Update From The Provider: ${formatUtcDateTime(setting.lastSettingsPushAt)}`}</Text>
          </Show>
          <FormGrid cols={2}>
            <FormTextField control={control} id="txtPaymentOrganizationId" name="providerOrganizationId" label="Merchant Organization Id" required autoFocus placeholder="Enter merchant organization id" inputFormat="digits" maxLength={STORE_PAYMENT_FIELD_LIMITS.organizationIdDigits} autoComplete="off" />
            <FormTextField control={control} id="txtPaymentOrgKey" name="orgKey" label="Merchant Key" type="password" placeholder="Enter merchant key" hint={setting.hasKey ? 'Leave empty to keep the saved key.' : 'Paste the key the provider gave the parish.'} maxLength={STORE_PAYMENT_FIELD_LIMITS.orgKey} autoComplete="new-password" />
            <Row gap={2}><FormSwitch fieldAligned control={control} id="chkPaymentAccountActive" name="isActive" label="Account Active" /><InfoTip text="The account is switched on." /></Row>
            <Row gap={2}><FormSwitch control={control} id="chkPaymentCardEnabled" name="isCardEnabled" label="Card Enabled" /><InfoTip text="The account takes card payments." /></Row>
          </FormGrid>
        </Stack>
      </FormSection>
      <Show when={canWrite}>
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSavePaymentAccount" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelPaymentAccount" variant="outline" onClick={cancel} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Show>
    </Form>
  )
  //#endregion
}
