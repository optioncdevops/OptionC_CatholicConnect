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
import { useStockIn, useStockItemOptions } from '../../hooks/useVirtualStore'
import type { StoreStockInFormValues } from '../../types/VirtualStore.types'
import { STORE_SOURCE_OPTIONS, emptyStockIn, newSubmissionKey, stockItemOptionLabel, toStockInInput } from '../../utils/storeInventoryUtils'
import { STORE_FIELD_LIMITS, storeStockInSchema } from '../../validators/VirtualStore.validator'

export interface StockInFormProps {
  pageTitle: string
  /** The item the form opens with (from a row menu), or undefined. */
  initialItemId?: number
}

/**
 * The Stock In tab: receive stock of one item (a purchase or a donation) with the day it came, a reference and notes. Every Save carries a new submission key, so a double
 * click or a retry cannot post the same delivery twice. A refused save stays on the form.
 */
export function StockInForm({ pageTitle, initialItemId }: StockInFormProps) {
  //#region Hooks
  const stockIn = useStockIn()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [submissionKey, setSubmissionKey] = useState(newSubmissionKey)
  const [searchText, setSearchText] = useState('')
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<StoreStockInFormValues>({ resolver: zodResolver(storeStockInSchema), defaultValues: emptyStockIn(initialItemId) })
  const itemId = useWatch({ control, name: 'itemId' })
  const options = useStockItemOptions({ search: emptyToUndefined(search), itemId: toPositiveInt(itemId) })
  //#endregion

  //#region Handlers
  const onValid = async (values: StoreStockInFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await stockIn.mutateAsync(toStockInInput(values, submissionKey)))
      setSubmissionKey(newSubmissionKey())
      reset(emptyStockIn())
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreStockInFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const cancel = () => { setFormError(undefined); reset(emptyStockIn()) }
  //#endregion

  //#region Render
  return (
    <Form id="formStockIn" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormSection id="sectionStockIn" title="Stock In" description="Record stock that came into the store. The quantity of the item goes up by what you enter.">
        <FormGrid cols={2}>
          <FormSelect control={control} id="ddlStockInItem" name="itemId" label="Item" required placeholder="Select item" options={(options.data ?? []).map((option) => ({ value: String(option.id), label: stockItemOptionLabel(option) }))} onSearch={setSearchText} />
          <FormTextField control={control} id="txtStockInQuantity" name="quantity" label="Quantity Received" required placeholder="Enter quantity received" inputFormat="digits" maxLength={STORE_FIELD_LIMITS.quantityDigits} autoComplete="off" />
          <FormSelect control={control} id="ddlStockInSource" name="sourceType" label="Source" required placeholder="Select source" options={STORE_SOURCE_OPTIONS} />
          <FormTextField control={control} id="dtpStockInDate" name="movementDate" label="Date Received" type="date" placeholder="Select date received" hint="Leave blank for today." />
          <FormTextField control={control} id="txtStockInReference" name="reference" label="Reference" placeholder="Enter reference, for example a purchase order" maxLength={STORE_FIELD_LIMITS.stockReference} autoComplete="off" />
          <FormSpan>
            <FormTextarea control={control} id="txtaStockInNotes" name="notes" label="Notes" placeholder="Enter notes" rows={3} maxLength={STORE_FIELD_LIMITS.stockNotes} />
          </FormSpan>
        </FormGrid>
      </FormSection>
      <FormRequiredNote id="txtStockInRequiredNote" />
      <FormActions>
        <Button startIcon={<Icon as={Save} />} id="btnSaveStockIn" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelStockIn" variant="outline" onClick={cancel} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}
