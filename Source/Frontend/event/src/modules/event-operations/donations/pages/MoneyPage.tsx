import { useSearchParams } from 'react-router-dom'
import { FormPanelSection } from '@app/components/form'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { BudgetsPanel } from '@modules/event-operations/budgets'
import { EventBand, useMergedSections, useOpenLastEvent } from '@modules/event-context'
import { InKindPanel } from '@modules/event-operations/in-kind-gifts'
import { eventIdFromQuery } from '../utils/donationUtils'
import { DonationEventPicker } from './partials/DonationEventPicker'
import { DonationsPanel } from './partials/DonationsPanel'

const PAGE_TITLE = 'Money'

/**
 * Money (`/budgets`, `/donations` and `/in-kind-gifts` open this one page): the budgets of one event with their summary, its donations with the totals and pledges, and its in-kind
 * items, one section under the other. The event comes from the address (`?eventId=12`); without it the page shows the event picker (searched on the server). A section shows only when
 * its module is on for the event (Donations also for a fund-raising event) and the role may open it, so with only some of them available only those show. The budgets and in-kind
 * sections come from their own modules (`BudgetsPanel`, `InKindPanel`), the places where this module uses another.
 */
export default function MoneyPage() {
  //#region Hooks
  const [params, setParams] = useSearchParams()
  const eventId = eventIdFromQuery(params.get('eventId'))
  useOpenLastEvent(eventId, setParams)
  const sections = useMergedSections('money', eventId)
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
      />
      {eventId === undefined ? (
        <DonationEventPicker pageTitle={PAGE_TITLE} onPick={(id) => { setParams({ eventId: String(id) }) }} />
      ) : (
        <EventBand id="txtMoneyEventName" eventId={eventId} name={undefined}>
          {sections.isPending && <PageSpinner />}
          {!sections.isPending && sections.paths.length === 0 && <FormPanelSection id="sectionNotice" title="Notice"><Alert tone="info" title={PAGE_TITLE}>Budgets, donations and in-kind gifts are switched off for this event in Event Settings.</Alert></FormPanelSection>}
          {!sections.isPending && sections.paths.includes('/budgets') && <BudgetsPanel eventId={eventId} pageTitle={PAGE_TITLE} />}
          {!sections.isPending && sections.paths.includes('/donations') && <DonationsPanel eventId={eventId} pageTitle={PAGE_TITLE} />}
          {!sections.isPending && sections.paths.includes('/in-kind-gifts') && <InKindPanel eventId={eventId} pageTitle={PAGE_TITLE} />}
        </EventBand>
      )}
    </Stack>
  )
  //#endregion
}
