import { ArrowLeftRight } from '@app/components/icons/fontAwesome'
import { useSearchParams } from 'react-router-dom'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Icon, PageSpinner } from '@app/components/ui'
import { EventBand, EventMoreMenu, MergedSectionsNav, useMergedSections } from '@modules/event-context'
import { SponsorsPanel } from '@modules/event-operations/sponsors'
import { eventIdFromQuery } from '../utils/speakerUtils'
import { SpeakerEventPicker } from './partials/SpeakerEventPicker'
import { SpeakersPanel } from './partials/SpeakersPanel'

const PAGE_TITLE = 'Speakers & Sponsors'

/**
 * Speakers And Sponsors (`/speakers` and `/sponsors` open this one page): the speakers and the sponsors of one event, one section under the other. The event comes from the address
 * (`?eventId=12`); without it the page shows the event picker (searched on the server). A section shows only when its module is switched on for the event in Event Settings and the role may
 * open it, so with only one of them on only that one shows. The sponsors section comes from the Sponsors module (`SponsorsPanel`), the one place where this module uses another.
 */
export default function SpeakerSponsorPage() {
  //#region Hooks
  const [params, setParams] = useSearchParams()
  const eventId = eventIdFromQuery(params.get('eventId'))
  const sections = useMergedSections('speakersSponsors', eventId)
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuSpeakerSponsorMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } }]} />
          </Show>
        }
      />
      {eventId === undefined ? (
        <SpeakerEventPicker pageTitle={PAGE_TITLE} onPick={(id) => { setParams({ eventId: String(id) }) }} />
      ) : (
        <>
          <EventBand id="txtSpeakerSponsorEventName" eventId={eventId} name={undefined} />
          {!sections.isPending && <MergedSectionsNav id="navSpeakersAndSponsors" items={sections.items} />}
          {sections.isPending && <PageSpinner />}
          {!sections.isPending && sections.paths.length === 0 && <Alert tone="info" title={PAGE_TITLE}>Speakers & Sponsors Are Switched Off For This Event In Event Settings.</Alert>}
          {!sections.isPending && sections.paths.includes('/speakers') && <SpeakersPanel eventId={eventId} pageTitle={PAGE_TITLE} />}
          {!sections.isPending && sections.paths.includes('/sponsors') && <SponsorsPanel eventId={eventId} pageTitle={PAGE_TITLE} />}
        </>
      )}
    </Stack>
  )
  //#endregion
}
