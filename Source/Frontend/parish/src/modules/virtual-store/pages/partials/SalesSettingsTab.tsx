import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSalesSetting, useSaveSalesSetting } from '../../hooks/useStoreSales'
import type { StoreSalesSettingFormValues } from '../../types/StoreSales.types'
import { emptySalesSetting, toSalesSettingFormValues, toSalesSettingInput } from '../../utils/storeSalesUtils'
import { STORE_SALES_FIELD_LIMITS, storeSalesSettingSchema } from '../../validators/StoreSales.validator'

export interface SalesSettingsTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Settings feature (118, the Admin by default); otherwise the form is read only. */
  canWrite: boolean
}

/**
 * The Sales Settings tab (feature 118, the Admin by default): the one tax rate of the store, the receipt prefix and footer, how many days after a sale a return is accepted (empty for no
 * limit) and the largest discount, in percent of the subtotal, that a role other than the Admin and the Pastor may give. The currency is the one of Store Settings.
 */
export function SalesSettingsTab({ pageTitle, canWrite }: SalesSettingsTabProps) {
  //#region Hooks
  const setting = useSalesSetting(true)
  const save = useSaveSalesSetting()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (setting.data ? toSalesSettingFormValues(setting.data) : undefined), [setting.data])
  const { control, handleSubmit, reset, formState: { isSubmitting, isDirty } } = useForm<StoreSalesSettingFormValues>({ resolver: zodResolver(storeSalesSettingSchema), defaultValues: emptySalesSetting(), values })
  //#endregion

  //#region Handlers
  const onValid = async (v: StoreSalesSettingFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toSalesSettingInput(v)))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreSalesSettingFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const cancel = () => { setFormError(undefined); reset(values) }
  //#endregion

  //#region Render
  if (setting.isLoading) return <PageSpinner />
  if (setting.error || !setting.data) return <Alert tone="danger" title={pageTitle}>{errorMessage(setting.error)}</Alert>

  return (
    <Form id="formSalesSetting" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting} readOnly={!canWrite}>
      <FormRequiredNote id="txtSalesSettingRequiredNote" />
      <FormSection id="sectionSalesTax" title="Tax And Discount" description={`Amounts are in ${setting.data.currency ?? 'the currency of Store Settings'}.`}>
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtSalesTaxRate" name="taxRate" label="Tax Rate (Percent)" required autoFocus placeholder="Enter tax rate" inputMode="decimal" maxLength={STORE_SALES_FIELD_LIMITS.percentText} hint="One rate for the whole store, added to the price after the discount." autoComplete="off" />
          <FormTextField control={control} id="txtSalesStaffMaxDiscount" name="staffMaxDiscountPercent" label="Staff Maximum Discount (Percent)" required placeholder="Enter staff maximum discount" inputMode="decimal" maxLength={STORE_SALES_FIELD_LIMITS.percentText} hint="The Admin and the Pastor may give any discount. Other roles are held to this percent of the subtotal." autoComplete="off" />
        </FormGrid>
      </FormSection>
      <FormSection id="sectionSalesReceipt" title="Receipts And Returns">
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtSalesReceiptPrefix" name="receiptPrefix" label="Receipt Prefix" required placeholder="Enter receipt prefix, for example R" maxLength={STORE_SALES_FIELD_LIMITS.receiptPrefix} hint="The receipt number is the prefix and a running number, for example R-000001." autoComplete="off" />
          <FormTextField control={control} id="txtSalesReturnPeriod" name="returnPeriodDays" label="Return Period (Days)" placeholder="Enter return period in days" inputFormat="digits" maxLength={STORE_SALES_FIELD_LIMITS.returnPeriodDigits} hint="A return is accepted this many days after the sale. Leave empty for no limit." autoComplete="off" />
          <FormSpan>
            <FormTextarea control={control} id="txtaSalesReceiptFooter" name="receiptFooter" label="Receipt Footer" placeholder="Enter receipt footer" rows={2} maxLength={STORE_SALES_FIELD_LIMITS.receiptFooter} showCount />
          </FormSpan>
        </FormGrid>
      </FormSection>
      <Show when={canWrite}>
        <FormActions>
          <Button startIcon={<Icon as={Save} />} id="btnSaveSalesSetting" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelSalesSetting" variant="outline" onClick={cancel} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Show>
    </Form>
  )
  //#endregion
}
