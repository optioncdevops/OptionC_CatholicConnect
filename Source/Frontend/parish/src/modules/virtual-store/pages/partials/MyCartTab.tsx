import { useEffect, useMemo, useState } from 'react'
import { Save, Trash2 } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRadioGroup, FormRequiredNote, FormSection, FormTextarea } from '@app/components/formControls'
import { Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useDeliveryFee } from '../../hooks/useStoreDelivery'
import { useCart, useClearCart, usePlaceOrder, useShopOptions } from '../../hooks/useStoreOrders'
import type { StoreCartFormValues } from '../../types/StoreOrders.types'
import { newSubmissionKey } from '../../utils/storeInventoryUtils'
import { STORE_FULFILMENT_OPTIONS } from '../../utils/storeDeliveryUtils'
import { emptyStoreCartForm, toPlaceOrderInput } from '../../utils/storeOrdersUtils'
import { effectivePaymentMode, isOnlineMode, paymentChoices } from '../../utils/storePaymentUtils'
import { moneyText } from '../../utils/storeSalesUtils'
import { isValidDeliveryZip, storeCartSchema } from '../../validators/StoreDelivery.validator'
import { STORE_FULFILMENT, STORE_ORDER_FIELD_LIMITS } from '../../validators/StoreOrders.validator'
import { CartDeliverySection } from './CartDeliverySection'
import { CartPaymentSection } from './CartPaymentSection'
import { CartLinesTable } from './CartLinesTable'
import { StorePayModal } from './StorePayModal'

interface MyCartFormProps {
  pageTitle: string
  /** Called after an order was placed, so My Orders can open. */
  onPlaced: () => void
  /** Called with the new order when it is paid online: the payment dialog opens for it. */
  onPayOrder: (orderId: number) => void
}

export interface MyCartTabProps {
  pageTitle: string
  /** Called after an order was placed, so My Orders can open. */
  onPlaced: () => void
}

/**
 * My Cart: the items the member keeps for an order (the cart reserves nothing), with the quantity of each, the totals and a note for the parish office. Place Order reserves the stock for
 * the hold time and the member collects and pays at the parish office (or, when the parish takes online payment, chooses Pay Online Now: the order is placed Awaiting Payment, Start Payment answers the hosted page address and the browser goes there to pay by card), or, when the parish delivers, chooses Delivery, gives an address and pays when the order arrives (the fee for the ZIP code is shown before placing). A retry of the same order carries the same key, so it cannot be placed twice.
 */
function MyCartForm({ pageTitle, onPlaced, onPayOrder }: MyCartFormProps) {
  //#region Hooks
  const options = useShopOptions()
  const ready = options.data?.orderingEnabled === true
  const cart = useCart(ready)
  const placeOrder = usePlaceOrder()
  const clearCart = useClearCart()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [submissionKey, setSubmissionKey] = useState(newSubmissionKey)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, setValue, formState: { isSubmitting } } = useForm<StoreCartFormValues>({ resolver: zodResolver(storeCartSchema), defaultValues: emptyStoreCartForm() })
  const fulfilmentType = useWatch({ control, name: 'fulfilmentType' })
  const zip = useWatch({ control, name: 'zip' })
  const paymentValue = useWatch({ control, name: 'paymentMode' })
  const delivery = options.data?.deliveryEnabled === true && fulfilmentType === String(STORE_FULFILMENT.delivery)
  const debouncedZip = useDebounce(zip, appConfig.searchDebounceMs)
  const fee = useDeliveryFee(delivery && ready && isValidDeliveryZip(debouncedZip) ? debouncedZip.trim() : undefined)
  const choices = useMemo(() => paymentChoices(options.data), [options.data])
  const paymentMode = effectivePaymentMode(paymentValue, choices)
  const onlineReady = choices.length > 0
  //#endregion

  //#region Effects
  useEffect(() => {
    const first = choices[0]
    if (first !== undefined && !choices.some((choice) => choice.value === paymentValue)) setValue('paymentMode', first.value)
  }, [choices, paymentValue, setValue])
  //#endregion

  //#region Handlers
  const onValid = async (values: StoreCartFormValues) => {
    setFormError(undefined)
    try {
      const placed = await placeOrder.mutateAsync(toPlaceOrderInput(values, submissionKey, paymentMode))
      notify.result(pageTitle, placed)
      setSubmissionKey(newSubmissionKey())
      reset(emptyStoreCartForm())
      if (isOnlineMode(paymentMode) && placed.data.orderId !== null) {
        onPayOrder(placed.data.orderId)
        return
      }
      onPlaced()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreCartFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const clear = async () => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await clearCart.mutateAsync())
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }
  //#endregion

  //#region Render
  if (options.isLoading) return <PageSpinner />
  if (options.error || !options.data) return <Alert tone="danger" title={pageTitle}>{errorMessage(options.error)}</Alert>
  if (!options.data.orderingEnabled) return <EmptyState title="Ordering Is Not Available Right Now" description="The parish store takes orders only in person at this time." />
  if (!options.data.hasMemberProfile) return <EmptyState title="No Member Profile Found" description="Your sign-in is not linked to a member of this parish. Please contact the parish office." />
  if (cart.isLoading) return <PageSpinner />
  if (cart.error || !cart.data) return <Alert tone="danger" title={pageTitle}>{errorMessage(cart.error)}</Alert>
  if (cart.data.lines.length === 0) return <EmptyState title="Your Cart Is Empty" description="Add items from the Shop tab, then come back here to place your order." />

  const currency = options.data.currency
  const { totals } = cart.data
  const feeData = delivery && isValidDeliveryZip(zip) && zip.trim() === debouncedZip.trim() ? fee.data : undefined
  const orderTotal = feeData?.total ?? totals.total
  return (
    <Stack gap={6}>
      <PrimaryCard id="cardCartLines" title="Items In Your Cart" description={`You pay online by card. An order that waits for its payment is held for ${String(options.data.paymentHoldMinutes)} minutes.`}>
        <CartLinesTable lines={cart.data.lines} currency={currency} pageTitle={pageTitle} />
      </PrimaryCard>
      <Form id="formMyCart" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <Show when={!onlineReady}>
          <Alert tone="warning" title="Ordering Is Not Available Yet">Online payment is not set up yet, so orders cannot be placed. Please contact the parish office.</Alert>
        </Show>
        <Show when={options.data.deliveryEnabled}>
          <FormSection id="sectionCartFulfilment" title="Pickup Or Delivery" description="Collect the order at the parish, or have it delivered to your address for a fee that depends on your ZIP code.">
            <FormRadioGroup control={control} id="rdoCartFulfilment" name="fulfilmentType" legend="Receive Your Order By" options={STORE_FULFILMENT_OPTIONS} inline />
          </FormSection>
        </Show>
        <Show when={delivery}>
          <CartDeliverySection control={control} pageTitle={pageTitle} currency={currency} deliveryNote={options.data.deliveryNote} feeLoading={fee.isFetching} feeError={fee.error ?? undefined} />
          <FormRequiredNote id="txtCartRequiredNote" placement="inline" />
        </Show>
        <Show when={onlineReady}>
          <CartPaymentSection holdMinutes={options.data.paymentHoldMinutes} />
        </Show>
        <FormSection id="sectionCartSummary" title="Order Summary">
        <Stack gap={1}>
          <Text id="txtCartSubtotal">{`Subtotal: ${moneyText(totals.subtotal, currency)}`}</Text>
          <Text id="txtCartTax">{`Tax (${String(totals.taxRate)} Percent): ${moneyText(totals.taxAmount, currency)}`}</Text>
          <Show when={feeData}>
            <Text id="txtCartDeliveryFee">{`Delivery Fee (${feeData?.zoneName ?? ''}): ${feeData?.isFree ? 'Free' : moneyText(feeData?.deliveryFee, currency)}`}</Text>
          </Show>
          <Text id="txtCartTotal" size="lg" weight="bold">{`Total: ${moneyText(orderTotal, currency)}`}</Text>
          <Show when={!delivery && options.data.pickupInstructions}>
            <Alert tone="info" title="Pickup Instructions">{options.data.pickupInstructions}</Alert>
          </Show>
        </Stack>
        <FormTextarea control={control} id="txtaCartNotes" name="notes" label="Note For The Parish Office" placeholder="Enter a note" rows={2} maxLength={STORE_ORDER_FIELD_LIMITS.orderNotes} />
        </FormSection>
        <FormActions>
          <Button startIcon={<Icon as={Save} />} id="btnPlaceOrder" type="submit" variant="primary" loading={isSubmitting} disabled={!onlineReady || totals.problemCount > 0 || (delivery && !feeData)}>Place Order And Pay</Button>
          <Button startIcon={<Icon as={Trash2} />} id="btnClearCart" variant="outline" onClick={() => { void clear() }} disabled={isSubmitting} loading={clearCart.isPending}>Clear Cart</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/**
 * My Cart with its payment dialog: Place Order And Pay places the order Awaiting Payment and opens the dialog for it (the card or bank account is typed there and goes to the API
 * only); closing the dialog, paid or not, opens My Orders, where an unpaid order still has Pay Now.
 */
export function MyCartTab({ pageTitle, onPlaced }: MyCartTabProps) {
  //#region States
  const [payOrderId, setPayOrderId] = useState<number>()
  //#endregion

  //#region Render
  return (
    <>
      <MyCartForm pageTitle={pageTitle} onPlaced={onPlaced} onPayOrder={setPayOrderId} />
      <StorePayModal
        open={payOrderId !== undefined}
        orderId={payOrderId ?? 0}
        pageTitle={pageTitle}
        onClose={() => { setPayOrderId(undefined); onPlaced() }}
        onPaid={(result) => { setPayOrderId(undefined); notify.result(pageTitle, result); onPlaced() }}
      />
    </>
  )
  //#endregion
}
