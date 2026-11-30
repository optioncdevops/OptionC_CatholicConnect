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
import { useAdjustStock, useStockItemOptions } from '../../hooks/useVirtualStore'
import type { StoreAdjustmentFormValues } from '../../types/VirtualStore.types'
import { emptyAdjustment, newSubmissionKey, stockItemOptionLabel, toAdjustmentInput } from '../../utils/storeInventoryUtils'
import { STORE_FIELD_LIMITS, storeAdjustmentSchema } from '../../validators/VirtualStore.validator'

export interface StockAdjustmentFormProps {
  pageTitle: string
  /** The item the form opens with (from a row menu or the item form), or undefined. */
  initialItemId?: number
}

/**
 * The single Adjustment of the Adjustments tab: the quantity counted on the shelf and the reason. The system records the difference between the count and the stock it
 * knew; it is never overwritten silently. Every Save carries a new submission key. A refused save stays on the form.
 */
export function StockAdjustmentForm({ pageTitle, initialItemId }: StockAdjustmentFormProps) {
  //#region Hooks
  const adjust = useAdjustStock()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [submissionKey, setSubmissionKey] = useState(newSubmissionKey)
  const [searchText, setSearchText] = useState('')
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<StoreAdjustmentFormValues>({ resolver: zodResolver(storeAdjustmentSchema), defaultValues: emptyAdjustment(initialItemId) })
  const itemId = useWatch({ control, name: 'itemId' })
  const options = useStockItemOptions({ search: emptyToUndefined(search), itemId: toPositiveInt(itemId) })
  //#endregion

  //#region Handlers
  const onValid = async (values: StoreAdjustmentFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await adjust.mutateAsync(toAdjustmentInput(values, submissionKey)))
      setSubmissionKey(newSubmissionKey())
      reset(emptyAdjustment())
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreAdjustmentFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const cancel = () => { setFormError(undefined); reset(emptyAdjustment()) }
  //#endregion

  //#region Render
  return (
    <Form id="formStockAdjustment" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormSection id="sectionStockAdjustment" title="Adjust One Item" description="Enter the quantity you counted. The difference from the quantity on record is saved as an adjustment, with your reason.">
        <FormGrid cols={2}>
          <FormSelect control={control} id="ddlAdjustmentItem" name="itemId" label="Item" required placeholder="Select item" options={(options.data ?? []).map((option) => ({ value: String(option.id), label: stockItemOptionLabel(option) }))} onSearch={setSearchText} />
          <FormTextField control={control} id="txtAdjustmentCounted" name="countedQuantity" label="Counted Quantity" required placeholder="Enter counted quantity" inputFormat="digits" maxLength={STORE_FIELD_LIMITS.quantityDigits} autoComplete="off" />
          <FormSpan>
            <FormTextField control={control} id="txtAdjustmentReason" name="reason" label="Reason" required placeholder="Enter reason, for example Annual Count" maxLength={STORE_FIELD_LIMITS.stockReason} autoComplete="off" />
          </FormSpan>
          <FormTextField control={control} id="dtpAdjustmentDate" name="movementDate" label="Date" type="date" placeholder="Select date" hint="Leave blank for today." />
          <FormTextField control={control} id="txtAdjustmentReference" name="reference" label="Reference" placeholder="Enter reference" maxLength={STORE_FIELD_LIMITS.stockReference} autoComplete="off" />
          <FormSpan>
            <FormTextarea control={control} id="txtaAdjustmentNotes" name="notes" label="Notes" placeholder="Enter notes" rows={3} maxLength={STORE_FIELD_LIMITS.stockNotes} />
          </FormSpan>
        </FormGrid>
      </FormSection>
      <FormRequiredNote id="txtAdjustmentRequiredNote" />
      <FormActions>
        <Button startIcon={<Icon as={Save} />} id="btnSaveAdjustment" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelAdjustment" variant="outline" onClick={cancel} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}
