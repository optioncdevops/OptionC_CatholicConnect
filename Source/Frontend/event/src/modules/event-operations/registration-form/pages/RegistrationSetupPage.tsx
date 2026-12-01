import { ArrowLeftRight } from '@app/components/icons/fontAwesome'
import { useSearchParams } from 'react-router-dom'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Icon, PageSpinner } from '@app/components/ui'
import { DiscountsPanel } from '@modules/event-operations/discounts'
import { EventBand, EventMoreMenu, MergedSectionsNav, useMergedSections } from '@modules/event-context'
import { TicketsPanel } from '@modules/event-operations/tickets'
import { eventIdFromQuery } from '../utils/registrationUtils'
import { RegistrationEventPicker } from './partials/RegistrationEventPicker'
import { RegistrationFormPanel } from './partials/RegistrationFormPanel'

const PAGE_TITLE = 'Registration Setup'

/**
 * Registration Setup (`/registration-form`, `/tickets` and `/discounts` open this one page): the registration form and settings, the tickets and the discounts of one event, one
 * section under the other. The event comes from the address (`?eventId=12`); without it the page shows the event picker. A section shows only when its module is on for the event
 * (Registration Form and Tickets follow the Registration Form switch, Discounts its own) and the role may open it. The tickets and discounts sections come from their own modules
 * (`TicketsPanel`, `DiscountsPanel`), the places where this module uses another.
 */
export default function RegistrationSetupPage() {
  //#region Hooks
  const [params, setParams] = useSearchParams()
  const eventId = eventIdFromQuery(params.get('eventId'))
  const sections = useMergedSections('registrationSetup', eventId)
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuRegistrationSetupMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } }]} />
          </Show>
        }
      />
      {eventId === undefined ? (
        <RegistrationEventPicker pageTitle={PAGE_TITLE} onPick={(id) => { setParams({ eventId: String(id) }) }} />
      ) : (
        <>
          <EventBand id="txtRegistrationSetupEventName" eventId={eventId} name={undefined} />
          {!sections.isPending && <MergedSectionsNav id="navRegistrationSetup" items={sections.items} />}
          {sections.isPending && <PageSpinner />}
          {!sections.isPending && sections.paths.length === 0 && <Alert tone="info" title={PAGE_TITLE}>The Registration Form, Tickets And Discounts Are Switched Off For This Event In Event Settings.</Alert>}
          {!sections.isPending && sections.paths.includes('/registration-form') && <RegistrationFormPanel eventId={eventId} pageTitle={PAGE_TITLE} />}
          {!sections.isPending && sections.paths.includes('/tickets') && <TicketsPanel eventId={eventId} pageTitle={PAGE_TITLE} />}
          {!sections.isPending && sections.paths.includes('/discounts') && <DiscountsPanel eventId={eventId} pageTitle={PAGE_TITLE} />}
        </>
      )}
    </Stack>
  )
  //#endregion
}
