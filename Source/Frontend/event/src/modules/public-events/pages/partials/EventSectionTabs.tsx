import { Show, Stack } from '@app/components/layout'
import type { PublicEventDetail } from '../../types/PublicEvent.types'
import { sectionTabs } from '../../utils/publicEventUtils'
import { EventPeopleCards } from './EventPeopleCards'
import { EventPhotoGallery } from './EventPhotoGallery'

export interface EventSectionTabsProps {
  event: PublicEventDetail
}

/**
 * The Speakers, Sponsors and Photo Gallery of the landing page, each as a separate banner one under the other (no tabs). A banner shows only when the event has something in it (the API
 * leaves a section out when its module is off), and nothing is drawn when the event has none.
 */
export function EventSectionTabs({ event }: EventSectionTabsProps) {
  //#region Functions
  const sections = sectionTabs(event).map((tab) => tab.key)
  //#endregion

  //#region Render
  return (
    <Show when={sections.length > 0}>
      <Stack gap={3}>
        <Show when={sections.includes('speakers')}>
          <EventPeopleCards event={event} section="speakers" />
        </Show>
        <Show when={sections.includes('sponsors')}>
          <EventPeopleCards event={event} section="sponsors" />
        </Show>
        <Show when={sections.includes('photos')}>
          <EventPhotoGallery event={event} />
        </Show>
      </Stack>
    </Show>
  )
  //#endregion
}
