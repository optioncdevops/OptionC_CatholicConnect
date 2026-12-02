import { useState } from 'react'
import { Save } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormTextField } from '@app/components/formControls'
import { Row } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { intToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useSaveCartLine } from '../../hooks/useStoreOrders'
import type { StoreCartLine, StoreCartQuantityFormValues } from '../../types/StoreOrders.types'
import { STORE_ORDER_FIELD_LIMITS, storeCartQuantitySchema } from '../../validators/StoreOrders.validator'

export interface CartQuantityCellProps {
  line: StoreCartLine
  pageTitle: string
}

/** The Quantity cell of a cart line: the quantity box with Update Quantity. The number is checked before it is sent; a refused save is shown on the cell with the API's message. */
export function CartQuantityCell({ line, pageTitle }: CartQuantityCellProps) {
  //#region Hooks
  const saveLine = useSaveCartLine()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StoreCartQuantityFormValues>({ resolver: zodResolver(storeCartQuantitySchema), values: { quantity: intToText(line.quantity) } })
  //#endregion

  //#region Handlers
  const onValid = async (values: StoreCartQuantityFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await saveLine.mutateAsync({ itemId: line.itemId, quantity: toPositiveInt(values.quantity) ?? 0 }))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreCartQuantityFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id={`formCartLine${String(line.itemId)}`} onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Row gap={3} wrap align="start">
        <FormTextField control={control} id={`txtCartLineQuantity${String(line.itemId)}`} name="quantity" label={`${line.itemName} Quantity`} hideLabel required placeholder="Enter quantity" inputFormat="digits" maxLength={STORE_ORDER_FIELD_LIMITS.quantityDigits} autoComplete="off" />
        <Button id={`btnUpdateCartLine${String(line.itemId)}`} type="submit" size="sm" variant="outline" startIcon={<Icon as={Save} />} loading={isSubmitting}>Update Quantity</Button>
      </Row>
    </Form>
  )
  //#endregion
}
