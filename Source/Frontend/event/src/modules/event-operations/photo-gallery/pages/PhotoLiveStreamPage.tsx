import { useSearchParams } from 'react-router-dom'
import { FormPanelSection } from '@app/components/form'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { EventBand, useMergedSections, useOpenLastEvent } from '@modules/event-context'
import { LiveStreamsPanel } from '@modules/event-operations/live-streaming'
import { eventIdFromQuery } from '../utils/photoGalleryUtils'
import { PhotoEventPicker } from './partials/PhotoEventPicker'
import { PhotoGalleryPanel } from './partials/PhotoGalleryPanel'

const PAGE_TITLE = 'Photos & Live Streaming'
/** The title when the event has no live streaming (an offline event): only the photo gallery shows. */
const PHOTO_ONLY_TITLE = 'Photo Gallery'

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
  useOpenLastEvent(eventId, setParams)
  const sections = useMergedSections('photosStreams', eventId)
  // An offline event has no live streaming, so its page is titled for the photo gallery alone (and while the sections load the full title stays).
  const pageTitle = eventId !== undefined && !sections.isPending && !sections.paths.includes('/live-streaming') ? PHOTO_ONLY_TITLE : PAGE_TITLE
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={pageTitle}
      />
      {eventId === undefined ? (
        <PhotoEventPicker pageTitle={pageTitle} onPick={(id) => { setParams({ eventId: String(id) }) }} />
      ) : (
        <EventBand id="txtPhotoLiveStreamEventName" eventId={eventId} name={undefined}>
          {sections.isPending && <PageSpinner />}
          {!sections.isPending && sections.paths.length === 0 && <FormPanelSection id="sectionNotice" title="Notice"><Alert tone="info" title={pageTitle}>Photo gallery & live streaming are not available for this event.</Alert></FormPanelSection>}
          {!sections.isPending && sections.paths.includes('/photo-gallery') && <PhotoGalleryPanel eventId={eventId} pageTitle={pageTitle} />}
          {!sections.isPending && sections.paths.includes('/live-streaming') && <LiveStreamsPanel eventId={eventId} pageTitle={pageTitle} />}
        </EventBand>
      )}
    </Stack>
  )
  //#endregion
}
