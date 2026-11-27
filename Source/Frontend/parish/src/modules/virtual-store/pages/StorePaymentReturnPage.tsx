import { useEffect, useRef, useState } from 'react'
import { ArrowLeft, RefreshCw } from '@app/components/icons/fontAwesome'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, EmptyState, Icon, PageSpinner, PrimaryCard, Skeleton } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useConfirmPaymentReturn, usePaymentStatus } from '../hooks/useStorePayment'
import { STORE_PAYMENT_OUTCOME_VIEW, isFinalPaymentOutcome, parsePaymentReturn, paymentOutcomeOf, recallPaymentStart, returnPaymentId } from '../utils/storePaymentUtils'
import { moneyText } from '../utils/storeSalesUtils'
import { STORE_PATHS } from '../utils/virtualStoreUtils'
import { PayNowButton } from './partials/PayNowButton'

const PAGE_TITLE = 'Payment Status'

/**
 * Where the hosted payment page sends the member back (`/virtual-store/payment-return`, the Return URL of the API). The address is a hint, never proof: the page sends its signed values
 * to Confirm Return (the server checks the signature and the age, stores nothing and never marks an order paid), then asks Get Payment Status every few seconds, a bounded number of
 * times, and shows what the API says: paid, being confirmed, failed or expired. The callback of the provider is what really marks the order paid. The return address carries the attempt, not the order, so the
 * order is the one this browser session sent to the hosted page; without it the page only links to My Orders. No card data is read or shown.
 */
export default function StorePaymentReturnPage() {
  //#region Hooks
  const { search } = useLocation()
  const navigate = useNavigate()
  const { mutate: confirmReturn, error: confirmError } = useConfirmPaymentReturn()
  //#endregion

  //#region States
  const [memo] = useState(recallPaymentStart)
  const paymentId = returnPaymentId(search)
  const orderId = memo !== undefined && memo.attemptId === paymentId ? memo.orderId : undefined
  const status = usePaymentStatus(orderId)
  const confirmed = useRef(false)
  //#endregion

  //#region Effects
  useEffect(() => {
    if (orderId === undefined || confirmed.current) return
    confirmed.current = true
    const input = parsePaymentReturn(search, orderId)
    if (input) confirmReturn(input)
  }, [orderId, search, confirmReturn])
  //#endregion

  //#region Handlers
  const goToOrders = () => { void navigate(STORE_PATHS.list, { state: { tab: 'orders' } }) }
  //#endregion

  //#region Render
  const back = <Button id="btnPaymentReturnOrders" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={goToOrders}>My Orders</Button>
  if (orderId === undefined) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
        <EmptyState title="We Could Not Match This Payment" description="Open My Orders to see the status of your order. If you paid, the order shows as paid as soon as the payment provider confirms it." action={back} />
      </Stack>
    )
  }
  if (status.isLoading) return <PageSpinner />

  const result = status.data
  const current = result?.data
  const outcome = paymentOutcomeOf(current)
  const view = STORE_PAYMENT_OUTCOME_VIEW[outcome]
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
      <Show when={status.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(status.error)}</Alert>
      </Show>
      <Show when={confirmError}>
        <Alert tone="warning" title={PAGE_TITLE}>{errorMessage(confirmError)}</Alert>
      </Show>
      <Show when={current}>
        {current ? (
          <PrimaryCard id="cardPaymentReturn" title={`Order ${current.orderNumber}`}>
            <Stack gap={4}>
              <Alert tone={view.tone} title={view.label}>{view.hint}</Alert>
              <Row gap={3} wrap>
                <Badge tone={view.tone}>{view.label}</Badge>
                <Text id="txtPaymentReturnOrderStatus" tone="muted">{`Order Status: ${current.statusName}`}</Text>
                <Text id="txtPaymentReturnPaymentStatus" tone="muted">{`Payment Status: ${current.paymentStatusName}`}</Text>
              </Row>
              <Text id="txtPaymentReturnAmount" size="lg" weight="bold">{`Amount: ${moneyText(current.amount, current.currency)}`}</Text>
              <Show when={current.paidAt}>
                <Text id="txtPaymentReturnPaidAt" tone="muted">{`Paid On ${formatUtcDateTime(current.paidAt)}`}</Text>
              </Show>
              <Show when={status.polling}>
                <Stack gap={2}>
                  <Skeleton height="md" />
                  <Text id="txtPaymentReturnWaiting" tone="muted">We are waiting for the payment provider to confirm your payment. This page checks again every few seconds.</Text>
                </Stack>
              </Show>
              <Show when={!status.polling && !isFinalPaymentOutcome(outcome)}>
                <Text id="txtPaymentReturnStillWaiting" tone="muted">The payment has not been confirmed yet. You can check again, or look at My Orders later: the order shows as paid as soon as the provider confirms it.</Text>
              </Show>
              <Row gap={2} wrap>
                <Show when={outcome === 'paid'}>
                  <Button id="btnPaymentReturnViewOrders" variant="primary" onClick={goToOrders}>View My Orders</Button>
                </Show>
                <Show when={current.canRetry && !status.polling && outcome !== 'paid' && outcome !== 'confirming'}>
                  <PayNowButton id="btnPaymentReturnTryAgain" orderId={current.orderId} pageTitle={PAGE_TITLE} label="Try Again" />
                </Show>
                <Show when={!status.polling && !isFinalPaymentOutcome(outcome)}>
                  <Button id="btnPaymentReturnCheckAgain" variant="outline" startIcon={<Icon as={RefreshCw} />} loading={status.isFetching} onClick={() => { void status.refetch() }}>Check Again</Button>
                </Show>
              </Row>
            </Stack>
          </PrimaryCard>
        ) : null}
      </Show>
    </Stack>
  )
  //#endregion
}
