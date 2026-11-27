import { useMemo, useState } from 'react'
import { Plus, Save, Trash2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSelect, FormTextField, FormTextarea } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal, SecondaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useMarkDelivered } from '../../hooks/useStoreDelivery'
import { useCompleteOrder } from '../../hooks/useStoreOrders'
import type { StoreOrderCompleteFormValues } from '../../types/StoreOrders.types'
import { newSubmissionKey } from '../../utils/storeInventoryUtils'
import { STORE_DELIVERY_PAYMENT_METHOD_OPTIONS, toDeliveredInput } from '../../utils/storeDeliveryUtils'
import { completeOrderFormValues, toOrderCompleteInput } from '../../utils/storeOrdersUtils'
import { STORE_PAYMENT_METHOD_OPTIONS, balanceDue, changeDue, emptySalePayment, moneyText, paymentsTotal } from '../../utils/storeSalesUtils'
import { STORE_DELIVERED_NOTES, STORE_DELIVERY_FIELD_LIMITS } from '../../validators/StoreDelivery.validator'
import { STORE_ORDER_FIELD_LIMITS, storeOrderCompleteSchema } from '../../validators/StoreOrders.validator'
import { STORE_SALES_FIELD_LIMITS, centsOf } from '../../validators/StoreSales.validator'

export interface OrderCompleteTarget {
  orderId: number
  orderNumber: string
  total: number
  currency: string | null
}

export interface OrderCompleteModalProps {
  /** The order being collected; null keeps the dialog closed. */
  order: OrderCompleteTarget | null
  pageTitle: string
  /** True when the order is a delivery handed over (Mark Delivered: cash or check only); false for a pickup (Complete Order). */
  delivery?: boolean
  onClose: () => void
}

interface OrderCompleteFormProps {
  order: OrderCompleteTarget
  pageTitle: string
  delivery: boolean
  onClose: () => void
}

/**
 * The payments taken when the member collects the order. The order's own prices and tax are used (nothing is recalculated); the payments must cover the total and change is only given
 * against cash. The figures are a preview, the server checks the same rules. A retry of the same form carries the same key, so the order cannot be completed twice.
 */
function OrderCompleteForm({ order, pageTitle, delivery, onClose }: OrderCompleteFormProps) {
  //#region Hooks
  const complete = useCompleteOrder()
  const delivered = useMarkDelivered()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [submissionKey] = useState(newSubmissionKey)
  //#endregion

  //#region Form
  const schema = useMemo(() => storeOrderCompleteSchema(centsOf(String(order.total)), delivery ? STORE_DELIVERED_NOTES : undefined), [order.total, delivery])
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<StoreOrderCompleteFormValues>({ resolver: zodResolver(schema), defaultValues: completeOrderFormValues(order.total) })
  const payments = useFieldArray({ control, name: 'payments' })
  const watchedPayments = useWatch({ control, name: 'payments' })
  const paid = paymentsTotal(watchedPayments)
  //#endregion

  //#region Handlers
  const payBalance = () => {
    const last = watchedPayments.length - 1
    const amount = balanceDue(paymentsTotal(watchedPayments.slice(0, last)), order.total)
    setValue(`payments.${last}.amount`, amount > 0 ? String(amount) : '', { shouldDirty: true })
  }

  const onValid = async (values: StoreOrderCompleteFormValues) => {
    setFormError(undefined)
    try {
      const result = delivery ? await delivered.mutateAsync(toDeliveredInput(order.orderId, values, submissionKey)) : await complete.mutateAsync(toOrderCompleteInput(order.orderId, values, submissionKey))
      notify.result(pageTitle, result)
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreOrderCompleteFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formOrderComplete" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Stack gap={4}>
        <Text id="txtOrderCompleteTotal" size="lg" weight="bold">{`Total: ${moneyText(order.total, order.currency)}`}</Text>
        <Text id="txtOrderCompleteHint" tone="muted">Record how the member paid. Never enter a card number: a reference is a check number or an approval code.</Text>
        {payments.fields.map((field, index) => (
          <SecondaryCard key={field.id}>
            <FormGrid cols={3}>
              <FormSelect control={control} id={`ddlOrderPaymentMethod${index}`} name={`payments.${index}.method`} label="Payment Method" required placeholder="Select payment method" options={delivery ? STORE_DELIVERY_PAYMENT_METHOD_OPTIONS : STORE_PAYMENT_METHOD_OPTIONS} clearable={false} />
              <FormTextField control={control} id={`txtOrderPaymentAmount${index}`} name={`payments.${index}.amount`} label="Amount Paid" required placeholder="Enter amount paid" inputMode="decimal" maxLength={STORE_SALES_FIELD_LIMITS.amountText} autoComplete="off" />
              <FormTextField control={control} id={`txtOrderPaymentReference${index}`} name={`payments.${index}.reference`} label="Reference" placeholder="Enter check number or approval code" maxLength={STORE_SALES_FIELD_LIMITS.paymentReference} autoComplete="off" />
            </FormGrid>
            <Show when={payments.fields.length > 1}>
              <Row gap={2} justify="end">
                <Button id={`btnRemoveOrderPayment${index}`} size="sm" variant="outline" startIcon={<Icon as={Trash2} />} onClick={() => { payments.remove(index) }}>Remove Payment</Button>
              </Row>
            </Show>
          </SecondaryCard>
        ))}
        <Row gap={2} wrap>
          <Button id="btnAddOrderPayment" size="sm" variant="outline" startIcon={<Icon as={Plus} />} disabled={payments.fields.length >= STORE_ORDER_FIELD_LIMITS.paymentsMax} onClick={() => { payments.append(emptySalePayment()) }}>Add Payment</Button>
          <Button id="btnPayOrderBalance" size="sm" variant="outline" onClick={payBalance}>Pay The Balance</Button>
        </Row>
        <Stack gap={1}>
          <Text id="txtOrderPaid">{`Paid: ${moneyText(paid, order.currency)}`}</Text>
          <Text id="txtOrderBalance" tone={balanceDue(paid, order.total) > 0 ? 'danger' : 'default'}>{`Balance Due: ${moneyText(balanceDue(paid, order.total), order.currency)}`}</Text>
          <Text id="txtOrderChange" weight="semibold">{`Change Due: ${moneyText(changeDue(paid, order.total), order.currency)}`}</Text>
        </Stack>
        <FormTextarea control={control} id="txtaOrderCompleteNotes" name="notes" label="Notes" placeholder="Enter notes" rows={2} maxLength={delivery ? STORE_DELIVERY_FIELD_LIMITS.note : STORE_ORDER_FIELD_LIMITS.orderNotes} />
      </Stack>
      <FormRequiredNote id="txtOrderCompleteRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveOrderComplete" type="submit" variant="primary" loading={isSubmitting}>{delivery ? 'Mark Delivered' : 'Complete Order'}</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelOrderComplete" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Complete Order": the member has collected the order and paid; the receipt is recorded as a sale and the stock is deducted once. */
export function OrderCompleteModal({ order, pageTitle, delivery = false, onClose }: OrderCompleteModalProps) {
  //#region Render
  return (
    <Modal id="dlgOrderComplete" open={order !== null} onClose={onClose} size="lg" title={delivery ? 'Mark Delivered' : 'Complete Order'} description={order ? `Order ${order.orderNumber}` : undefined}>
      {order ? <OrderCompleteForm key={order.orderId} order={order} pageTitle={pageTitle} delivery={delivery} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
