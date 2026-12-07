import { useMemo, useState } from 'react'
import { CreditCard, Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormSection, FormSwitch, FormTextField } from '@app/components/formControls'
import { Show, Stack, Text } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSavePaymentAccount } from '../../hooks/useStorePayment'
import type { StorePaymentAccount, StorePaymentAccountFormValues } from '../../types/StorePayment.types'
import { switchStateText, toPaymentAccountFormValues, toPaymentAccountInput } from '../../utils/storePaymentUtils'
import { STORE_PAYMENT_FIELD_LIMITS, STORE_PAYMENT_MESSAGES, storePaymentAccountSchema } from '../../validators/StorePayment.validator'

export interface PaymentAccountFormProps {
  pageTitle: string
  /** The MattMoney settings read from the API (never a key). */
  account: StorePaymentAccount
  /** True with Read/Write on the Store Online Payment feature (126): the settings can be saved. */
  canWrite: boolean
}

/**
 * The MattMoney settings of the parish (a copy of Donor's Payment Settings): MattMoney's Organization Id, the Organization Key and the Application Key (both write-only: the page only says whether
 * one is saved, an empty field keeps it) and the accepted methods, Accept Credit Cards and Accept eCheck. Save sends them; the API checks a new Organization Key with MattMoney and answers the message
 * shown in the toast (a key MattMoney refuses or an id of another parish is shown in the form). The typed keys are cleared after every save.
 */
export function PaymentAccountForm({ pageTitle, account, canWrite }: PaymentAccountFormProps) {
  //#region Hooks
  const save = useSavePaymentAccount()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => toPaymentAccountFormValues(account), [account])
  const { control, handleSubmit, setValue, reset, formState: { isSubmitting, isDirty } } = useForm<StorePaymentAccountFormValues>({ resolver: zodResolver(storePaymentAccountSchema), defaultValues: values, values })
  const isCardEnabled = useWatch({ control, name: 'isCardEnabled' })
  const isAchEnabled = useWatch({ control, name: 'isAchEnabled' })
  //#endregion

  //#region Handlers
  const onValid = async (v: StorePaymentAccountFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toPaymentAccountInput(v)))
    } catch (e) {
      notify.failure(pageTitle, e)
      setFormError(errorMessage(e))
    } finally {
      // The keys were in the request only: clear the fields and drop the mutation.
      setValue('orgKey', '')
      setValue('appKey', '')
      save.reset()
    }
  }

  const onInvalid = (errors: FieldErrors<StorePaymentAccountFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const cancel = () => { setFormError(undefined); reset(values) }
  //#endregion

  //#region Render
  return (
    <Form id="formPaymentAccount" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting} readOnly={!canWrite}>
      <FormSection id="sectionPaymentAccount" icon={<Icon as={CreditCard} />} title="MattMoney" description="The account of the parish with MattMoney. The keys are never shown again after you save them.">
        <Stack gap={4}>
          <FormGrid cols={2}>
            <FormTextField control={control} id="txtPaymentOrganizationId" name="providerOrganizationId" label="MattMoney Organization Id" required autoFocus placeholder="Enter mattmoney organization id" inputFormat="digits" maxLength={STORE_PAYMENT_FIELD_LIMITS.organizationIdDigits} autoComplete="off" />
            <FormTextField
              control={control}
              id="txtPaymentOrgKey"
              name="orgKey"
              label="Organization Key"
              type="password"
              placeholder="Enter organization key"
              hint={account.hasOrgKey ? STORE_PAYMENT_MESSAGES.keySaved : STORE_PAYMENT_MESSAGES.keyMissing}
              maxLength={STORE_PAYMENT_FIELD_LIMITS.orgKey}
              autoComplete="new-password"
            />
            <FormTextField
              control={control}
              id="txtPaymentAppKey"
              name="appKey"
              label="Application Key"
              type="password"
              placeholder="Enter application key"
              hint={account.hasAppKey ? STORE_PAYMENT_MESSAGES.keySaved : STORE_PAYMENT_MESSAGES.keyMissing}
              maxLength={STORE_PAYMENT_FIELD_LIMITS.appKey}
              autoComplete="new-password"
            />
            <FormSwitch fieldAligned control={control} id="chkAcceptCreditCards" name="isCardEnabled" label="Accept Credit Cards" description={switchStateText(isCardEnabled)} />
            <FormSwitch fieldAligned control={control} id="chkAcceptECheck" name="isAchEnabled" label="Accept eCheck" description={switchStateText(isAchEnabled)} />
          </FormGrid>
          <Show when={account.settingsUpdatedOn}>
            <Text id="txtPaymentAccountUpdated" tone="muted">{`Last Updated: ${formatUtcDateTime(account.settingsUpdatedOn)}`}</Text>
          </Show>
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
