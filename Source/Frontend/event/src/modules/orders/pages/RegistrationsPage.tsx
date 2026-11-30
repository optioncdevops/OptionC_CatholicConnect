import { ArrowLeftRight } from '@app/components/icons/fontAwesome'
import { useSearchParams } from 'react-router-dom'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Icon, PageSpinner } from '@app/components/ui'
import { AttendeesPanel } from '@modules/event-operations/attendees'
import { BadgesPanel } from '@modules/event-operations/badges'
import { CheckInPanel } from '@modules/event-operations/check-in'
import { EventBand, EventMoreMenu, MergedSectionsNav, useMergedSections } from '@modules/event-context'
import { eventIdFromQuery } from '../utils/orderUtils'
import { OrderEventPicker } from './partials/OrderEventPicker'
import { OrdersPanel } from './partials/OrdersPanel'

const PAGE_TITLE = 'Registrations'

/**
 * Registrations (`/orders`, `/attendees`, `/check-in` and `/badges` open this one page): the orders (bookings), the attendees, the check-in and the badges of one event, one section
 * under the other. The event comes from the address (`?eventId=12`); without it the page shows the event picker. Orders show when the Registration Form switch of the event is on;
 * Attendees, Check-In and Badges are pages of every event; each also needs the role's right for its own page. The attendees, check-in and badges sections come from their own modules
 * (`AttendeesPanel`, `CheckInPanel`, `BadgesPanel`), the places where this module uses another.
 */
export default function RegistrationsPage() {
  //#region Hooks
  const [params, setParams] = useSearchParams()
  const eventId = eventIdFromQuery(params.get('eventId'))
  const sections = useMergedSections('registrations', eventId)
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuRegistrationsMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } }]} />
          </Show>
        }
      />
      {eventId === undefined ? (
        <OrderEventPicker pageTitle={PAGE_TITLE} onPick={(id) => { setParams({ eventId: String(id) }) }} />
      ) : (
        <>
          <EventBand id="txtRegistrationsEventName" eventId={eventId} name={undefined} />
          {!sections.isPending && <MergedSectionsNav id="navRegistrations" items={sections.items} />}
          {sections.isPending && <PageSpinner />}
          {!sections.isPending && sections.paths.length === 0 && <Alert tone="info" title={PAGE_TITLE}>No Registration Page Is Available For This Event With Your Role.</Alert>}
          {!sections.isPending && sections.paths.includes('/orders') && <OrdersPanel eventId={eventId} pageTitle={PAGE_TITLE} />}
          {!sections.isPending && sections.paths.includes('/attendees') && <AttendeesPanel eventId={eventId} pageTitle={PAGE_TITLE} />}
          {!sections.isPending && sections.paths.includes('/check-in') && <CheckInPanel eventId={eventId} pageTitle={PAGE_TITLE} />}
          {!sections.isPending && sections.paths.includes('/badges') && <BadgesPanel eventId={eventId} pageTitle={PAGE_TITLE} />}
        </>
      )}
    </Stack>
  )
  //#endregion
}
