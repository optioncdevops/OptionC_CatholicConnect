import { useSearchParams } from 'react-router-dom'
import { FormPanelSection } from '@app/components/form'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { BadgesPanel } from '@modules/event-operations/badges'
import { CheckInPanel } from '@modules/event-operations/check-in'
import { EventBand, useMergedSections, useOpenLastEvent } from '@modules/event-context'
import { eventIdFromQuery } from '../utils/orderUtils'
import { OrderEventPicker } from './partials/OrderEventPicker'
import { OrdersPanel } from './partials/OrdersPanel'

const PAGE_TITLE = 'Registrations'

/**
 * Registrations (`/orders`, `/attendees`, `/check-in` and `/badges` open this one page): the orders (bookings), the attendees, the check-in and the badges of one event, one section
 * under the other. The event comes from the address (`?eventId=12`); without it the page shows the event picker. Orders show when the Registration Form switch of the event is on;
 * Check-In and Badges are pages of every event; each also needs the role's right for its own page (the attendees list has no section here any more: the check-in section lists the attendees to check in). The check-in and badges sections come from their own modules
 */
export default function RegistrationsPage() {
  //#region Hooks
  const [params, setParams] = useSearchParams()
  const eventId = eventIdFromQuery(params.get('eventId'))
  useOpenLastEvent(eventId, setParams)
  const sections = useMergedSections('registrations', eventId)
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
      />
      {eventId === undefined ? (
        <OrderEventPicker pageTitle={PAGE_TITLE} onPick={(id) => { setParams({ eventId: String(id) }) }} />
      ) : (
        <EventBand id="txtRegistrationsEventName" eventId={eventId} name={undefined}>
          {sections.isPending && <PageSpinner />}
          {!sections.isPending && sections.paths.length === 0 && <FormPanelSection id="sectionNotice" title="Notice"><Alert tone="info" title={PAGE_TITLE}>No registration page is available for this event with your role.</Alert></FormPanelSection>}
          {!sections.isPending && sections.paths.includes('/orders') && <OrdersPanel eventId={eventId} pageTitle={PAGE_TITLE} />}
          {!sections.isPending && sections.paths.includes('/check-in') && <CheckInPanel eventId={eventId} pageTitle={PAGE_TITLE} />}
          {!sections.isPending && sections.paths.includes('/badges') && <BadgesPanel eventId={eventId} pageTitle={PAGE_TITLE} />}
        </EventBand>
      )}
    </Stack>
  )
  //#endregion
}
