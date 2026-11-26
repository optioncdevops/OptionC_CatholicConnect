import { ArrowLeftRight } from '@app/components/icons/fontAwesome'
import { useSearchParams } from 'react-router-dom'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Icon, PageSpinner } from '@app/components/ui'
import { EventBand, EventMoreMenu, MergedSectionsNav, useMergedSections } from '@modules/event-context'
import { PromotionEventPicker } from '../components/PromotionEventPicker'
import { eventIdFromQuery } from '../utils/promotionUtils'
import { InvitationsPanel } from './partials/InvitationsPanel'
import { PromotionLinksPanel } from './partials/PromotionLinksPanel'

const PAGE_TITLE = 'Promotions'

/**
 * Promotions (the Events right; no menu entry, opened from the event page; `/marketing` and `/send-invitations` open this one page): the Promotion Links section (registration and
 * invitation links, share buttons) and the Send Invitations section (the form and the history), one under the other, for one event. The event comes from the address
 * (`?eventId=12`); without it the page shows the event picker. Both sections show for an event that is not Completed, the legacy rule of the event tab.
 */
export default function PromotionsPage() {
  //#region Hooks
  const [params, setParams] = useSearchParams()
  const eventId = eventIdFromQuery(params.get('eventId'))
  const sections = useMergedSections('promotions', eventId)
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuPromotionsMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } }]} />
          </Show>
        }
      />
      {eventId === undefined ? (
        <PromotionEventPicker id="ddlPromotionEvent" pageTitle={PAGE_TITLE} onPick={(id) => { setParams({ eventId: String(id) }) }} />
      ) : (
        <>
          <EventBand id="txtPromotionEventName" eventId={eventId} name={undefined} />
          {!sections.isPending && <MergedSectionsNav id="navPromotions" items={sections.items} />}
          {sections.isPending && <PageSpinner />}
          {!sections.isPending && sections.paths.length === 0 && <Alert tone="info" title={PAGE_TITLE}>Promotions Are Not Available For A Completed Event.</Alert>}
          {!sections.isPending && sections.paths.includes('/marketing') && <PromotionLinksPanel eventId={eventId} pageTitle={PAGE_TITLE} />}
          {!sections.isPending && sections.paths.includes('/send-invitations') && <InvitationsPanel eventId={eventId} pageTitle={PAGE_TITLE} />}
        </>
      )}
    </Stack>
  )
  //#endregion
}
