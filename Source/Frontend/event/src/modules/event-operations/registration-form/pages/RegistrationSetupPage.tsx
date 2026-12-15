import { useSearchParams } from 'react-router-dom'
import { FormPanelSection } from '@app/components/form'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { DiscountsPanel } from '@modules/event-operations/discounts'
import { EventBand, EventSummaryNote, useMergedSections, useOpenLastEvent } from '@modules/event-context'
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
  useOpenLastEvent(eventId, setParams)
  const sections = useMergedSections('registrationSetup', eventId)
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
      />
      {eventId === undefined ? (
        <RegistrationEventPicker pageTitle={PAGE_TITLE} onPick={(id) => { setParams({ eventId: String(id) }) }} />
      ) : (
        <EventBand id="txtRegistrationSetupEventName" eventId={eventId} name={undefined} separateChildren={!sections.isPending && sections.paths.includes('/registration-form')}>
          {sections.isPending && <PageSpinner />}
          {!sections.isPending && sections.paths.length === 0 && <FormPanelSection id="sectionNotice" title="Notice"><Alert tone="info" title={PAGE_TITLE}>The registration form, tickets and discounts are switched off for this event in Event Settings.</Alert></FormPanelSection>}
          {!sections.isPending && sections.paths.includes('/registration-form') && (
            <RegistrationFormPanel
              eventId={eventId}
              pageTitle={PAGE_TITLE}
              summary={<EventSummaryNote id="txtRegistrationSetupEventName" eventId={eventId} />}
              sections={[
                ...(sections.paths.includes('/tickets') ? [{ id: 'sectionTickets', title: 'Tickets', body: <TicketsPanel eventId={eventId} pageTitle={PAGE_TITLE} inPanel /> }] : []),
                ...(sections.paths.includes('/discounts') ? [{ id: 'sectionDiscounts', title: 'Discounts', body: <DiscountsPanel eventId={eventId} pageTitle={PAGE_TITLE} inPanel /> }] : []),
              ]}
            />
          )}
          {!sections.isPending && !sections.paths.includes('/registration-form') && sections.paths.includes('/tickets') && <FormPanelSection id="sectionTickets" title="Tickets"><TicketsPanel eventId={eventId} pageTitle={PAGE_TITLE} inPanel /></FormPanelSection>}
          {!sections.isPending && !sections.paths.includes('/registration-form') && sections.paths.includes('/discounts') && <FormPanelSection id="sectionDiscounts" title="Discounts"><DiscountsPanel eventId={eventId} pageTitle={PAGE_TITLE} inPanel /></FormPanelSection>}
        </EventBand>
      )}
    </Stack>
  )
  //#endregion
}
