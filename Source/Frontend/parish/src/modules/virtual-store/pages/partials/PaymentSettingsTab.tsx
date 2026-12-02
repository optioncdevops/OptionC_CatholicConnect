import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSwitch, FormTextField } from '@app/components/formControls'
import { Grid, PagePanel, Row, Show } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { usePaymentAccount, usePaymentSettings, useSavePaymentSettings } from '../../hooks/useStorePayment'
import type { StorePaymentSettingFormValues } from '../../types/StorePayment.types'
import { emptyStorePaymentSetting, toPaymentSettingFormValues, toPaymentSettingInput } from '../../utils/storePaymentUtils'
import { STORE_PAYMENT_FIELD_LIMITS, storePaymentSettingSchema } from '../../validators/StorePayment.validator'
import { PaymentAccountForm } from './PaymentAccountForm'
import { InfoTip } from './InfoTip'

export interface PaymentSettingsTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Online Payment feature (126): the settings and the account can be saved. */
  canWrite: boolean
}

/**
 * The Payment Settings (feature 126, Admin and Pastor): whether members can pay online, whether paying at pickup stays allowed and how long an unpaid online order is held, and, in a second
 * form, the MattMoney settings (a copy of Donor's Payment Settings). Online payment is off until it is turned on, and the API refuses to turn it on until the account is ready.
 */
export function PaymentSettingsTab({ pageTitle, canWrite }: PaymentSettingsTabProps) {
  //#region Hooks
  const setting = usePaymentSettings(true)
  const account = usePaymentAccount(true)
  const save = useSavePaymentSettings()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (setting.data ? toPaymentSettingFormValues(setting.data) : undefined), [setting.data])
  const { control, handleSubmit, reset, formState: { isSubmitting, isDirty } } = useForm<StorePaymentSettingFormValues>({ resolver: zodResolver(storePaymentSettingSchema), defaultValues: emptyStorePaymentSetting(), values })
  //#endregion

  //#region Handlers
  const onValid = async (v: StorePaymentSettingFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toPaymentSettingInput(v)))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StorePaymentSettingFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const cancel = () => { setFormError(undefined); reset(values) }
  //#endregion

  //#region Render
  if (setting.isLoading || account.isLoading) return <PageSpinner />
  if (setting.error || !setting.data) return <Alert tone="danger" title={pageTitle}>{errorMessage(setting.error)}</Alert>
  if (account.error || !account.data) return <Alert tone="danger" title={pageTitle}>{errorMessage(account.error)}</Alert>

  return (
    <Grid cols={2} gap={8}>
      <Form id="formPaymentSetting" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting} readOnly={!canWrite}>
        <FormRequiredNote id="txtPaymentSettingRequiredNote" />
        <PagePanel>
          <FormGrid cols={2}>
            <Row gap={2}><FormSwitch control={control} id="chkOnlinePaymentEnabled" name="onlinePaymentEnabled" label="Online Payment Enabled" /><InfoTip text="Members place their orders and pay for them online by card. Needs a ready merchant account. While it is off, members cannot place orders." /></Row>
            <FormTextField control={control} id="txtPaymentHoldMinutes" name="paymentHoldMinutes" label="Payment Hold Minutes" required placeholder="Enter payment hold minutes" inputFormat="digits" maxLength={STORE_PAYMENT_FIELD_LIMITS.holdDigits} hint="How long an unpaid online order holds the stock, from 5 to 240 minutes." autoComplete="off" />
          </FormGrid>
        </PagePanel>
        <Show when={canWrite}>
          <FormActions variant="inline">
            <Button startIcon={<Icon as={Save} />} id="btnSavePaymentSetting" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
            <Button startIcon={<Icon as={X} />} id="btnCancelPaymentSetting" variant="outline" onClick={cancel} disabled={isSubmitting}>Cancel</Button>
          </FormActions>
        </Show>
      </Form>
      <PaymentAccountForm pageTitle={pageTitle} account={account.data} canWrite={canWrite} />
    </Grid>
  )
  //#endregion
}
