import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Button, Icon } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import { useStockItemOptions, useStockOut } from '../../hooks/useVirtualStore'
import type { StoreStockOutFormValues } from '../../types/VirtualStore.types'
import { STORE_STOCK_OUT_REASON_OPTIONS, emptyStockOut, newSubmissionKey, stockItemOptionLabel, toStockOutInput } from '../../utils/storeInventoryUtils'
import { STORE_FIELD_LIMITS, storeStockOutSchema } from '../../validators/VirtualStore.validator'

export interface StockOutFormProps {
  pageTitle: string
  /** The item the form opens with (from a row menu), or undefined. */
  initialItemId?: number
}

/**
 * The Stock Out tab: take stock of one item out of the store (damage, loss, internal use or free distribution). The quantity cannot be more than the physical stock; the API
 * refuses it. Every Save carries a new submission key, so a double click or a retry cannot post the same movement twice. A refused save stays on the form.
 */
export function StockOutForm({ pageTitle, initialItemId }: StockOutFormProps) {
  //#region Hooks
  const stockOut = useStockOut()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [submissionKey, setSubmissionKey] = useState(newSubmissionKey)
  const [searchText, setSearchText] = useState('')
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<StoreStockOutFormValues>({ resolver: zodResolver(storeStockOutSchema), defaultValues: emptyStockOut(initialItemId) })
  const itemId = useWatch({ control, name: 'itemId' })
  const options = useStockItemOptions({ search: emptyToUndefined(search), itemId: toPositiveInt(itemId) })
  //#endregion

  //#region Handlers
  const onValid = async (values: StoreStockOutFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await stockOut.mutateAsync(toStockOutInput(values, submissionKey)))
      setSubmissionKey(newSubmissionKey())
      reset(emptyStockOut())
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreStockOutFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const cancel = () => { setFormError(undefined); reset(emptyStockOut()) }
  //#endregion

  //#region Render
  return (
    <Form id="formStockOut" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormSection id="sectionStockOut" title="Stock Out" description="Record stock that left the store for a reason other than a sale. The quantity of the item goes down by what you enter.">
        <FormGrid cols={2}>
          <FormSelect control={control} id="ddlStockOutItem" name="itemId" label="Item" required placeholder="Select item" options={(options.data ?? []).map((option) => ({ value: String(option.id), label: stockItemOptionLabel(option) }))} onSearch={setSearchText} />
          <FormTextField control={control} id="txtStockOutQuantity" name="quantity" label="Quantity Removed" required placeholder="Enter quantity removed" inputFormat="digits" maxLength={STORE_FIELD_LIMITS.quantityDigits} autoComplete="off" />
          <FormSelect control={control} id="ddlStockOutReason" name="reasonCode" label="Reason" required placeholder="Select reason" options={STORE_STOCK_OUT_REASON_OPTIONS} />
          <FormTextField control={control} id="dtpStockOutDate" name="movementDate" label="Date" type="date" placeholder="Select date" hint="Leave blank for today." />
          <FormTextField control={control} id="txtStockOutReference" name="reference" label="Reference" placeholder="Enter reference, for example an event" maxLength={STORE_FIELD_LIMITS.stockReference} autoComplete="off" />
          <FormSpan>
            <FormTextarea control={control} id="txtaStockOutNotes" name="notes" label="Notes" placeholder="Enter notes" rows={3} maxLength={STORE_FIELD_LIMITS.stockNotes} />
          </FormSpan>
        </FormGrid>
      </FormSection>
      <FormRequiredNote id="txtStockOutRequiredNote" />
      <FormActions>
        <Button startIcon={<Icon as={Save} />} id="btnSaveStockOut" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelStockOut" variant="outline" onClick={cancel} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}
