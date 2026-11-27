import { Navigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE } from '@app/components/dataTable'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { DiscountLockNotice } from '../components/DiscountLockNotice'
import { useDiscount, useDiscountList, useDiscountTickets } from '../hooks/useDiscounts'
import { discountListPath, toDiscountFormState, toDiscountQuery } from '../utils/discountUtils'
import { DiscountForm } from './partials/DiscountForm'
import { EventBand, useRouteIdentity } from '@modules/event-context'

const PAGE_TITLE = 'Discount Details'

/** The first page of one row: the call only reads the event header (name, Completed, module switch) of the list. */
const HEADER_STATE = { ...INITIAL_TABLE_STATE, pageSize: 1 }

/**
 * Add (`/add-discount`) and edit (`/edit-discount`) a discount of one event; the event and the discount id travel in the router state (rule F-22), a
 * page opened without them returns to the list. The form is read only (no Save) for a Read Only role, a Completed event or an event whose Discounts
 * module is off: the list opens it as View then.
 */
export default function DiscountFormPage() {
  //#region Hooks
  const access = useFeatureAccess('/discounts')
  const formState = toDiscountFormState(useRouteIdentity())
  const eventId = formState?.eventId ?? 0
  const header = useDiscountList(toDiscountQuery(eventId, HEADER_STATE))
  const existing = useDiscount(eventId, formState?.id)
  const tickets = useDiscountTickets(eventId)
  //#endregion

  //#region Render
  if (!formState) return <Navigate to="/discounts" replace />
  if (header.isLoading || existing.isLoading || tickets.isLoading) return <PageSpinner />
  if (header.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(header.error)}</Alert>
  if (existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (tickets.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(tickets.error)}</Alert>
  if (!header.data || !tickets.data || (formState.id !== undefined && !existing.data)) return <PageSpinner />

  const event = header.data
  const canChange = access.canWrite && !event.isCompleted && event.isModuleEnabled
  if (formState.id === undefined && !canChange) return <Navigate to={discountListPath(eventId)} replace />
  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <EventBand id="txtDiscountEventName" eventId={eventId} name={event.eventName} />
      <DiscountLockNotice pageTitle={PAGE_TITLE} isCompleted={event.isCompleted} isModuleEnabled={event.isModuleEnabled} />
      <DiscountForm key={existing.data?.id ?? 0} eventId={eventId} discount={existing.data} tickets={tickets.data} canChange={canChange} pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}
