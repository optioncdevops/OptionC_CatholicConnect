import { ArrowLeftRight } from '@app/components/icons/fontAwesome'
import { useSearchParams } from 'react-router-dom'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Icon, PageSpinner } from '@app/components/ui'
import { EventBand, EventMoreMenu, MergedSectionsNav, useMergedSections } from '@modules/event-context'
import { LiveStreamsPanel } from '@modules/event-operations/live-streaming'
import { eventIdFromQuery } from '../utils/photoGalleryUtils'
import { PhotoEventPicker } from './partials/PhotoEventPicker'
import { PhotoGalleryPanel } from './partials/PhotoGalleryPanel'

const PAGE_TITLE = 'Photos & Live Streaming'

/**
 * Photos And Live Streaming (`/photo-gallery` and `/live-streaming` open this one page): the photo gallery of one event and, for an online event, its live streams, one section under
 * the other. The event comes from the address (`?eventId=12`); without it the page shows the event picker (searched on the server). A section shows only when it qualifies for the event
 * (Photo Gallery: its switch is on; Live Streaming: the event is online and not Completed) and the role may open it, so with only one of them available only that one shows. The live
 * streams section comes from the Live Streaming module (`LiveStreamsPanel`), the one place where this module uses another.
 */
export default function PhotoLiveStreamPage() {
  //#region Hooks
  const [params, setParams] = useSearchParams()
  const eventId = eventIdFromQuery(params.get('eventId'))
  const sections = useMergedSections('photosStreams', eventId)
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuPhotoLiveStreamMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } }]} />
          </Show>
        }
      />
      {eventId === undefined ? (
        <PhotoEventPicker pageTitle={PAGE_TITLE} onPick={(id) => { setParams({ eventId: String(id) }) }} />
      ) : (
        <>
          <EventBand id="txtPhotoLiveStreamEventName" eventId={eventId} name={undefined} />
          {!sections.isPending && <MergedSectionsNav id="navPhotosAndLiveStreaming" items={sections.items} />}
          {sections.isPending && <PageSpinner />}
          {!sections.isPending && sections.paths.length === 0 && <Alert tone="info" title={PAGE_TITLE}>Photo Gallery & Live Streaming Are Not Available For This Event.</Alert>}
          {!sections.isPending && sections.paths.includes('/photo-gallery') && <PhotoGalleryPanel eventId={eventId} pageTitle={PAGE_TITLE} />}
          {!sections.isPending && sections.paths.includes('/live-streaming') && <LiveStreamsPanel eventId={eventId} pageTitle={PAGE_TITLE} />}
        </>
      )}
    </Stack>
  )
  //#endregion
}
