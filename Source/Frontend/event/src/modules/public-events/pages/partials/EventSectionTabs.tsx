import { useState } from 'react'
import { Show, Stack } from '@app/components/layout'
import { Tabs } from '@app/components/ui'
import type { PublicEventDetail } from '../../types/PublicEvent.types'
import { sectionTabs, type EventSection } from '../../utils/publicEventUtils'
import { EventPeopleCards } from './EventPeopleCards'
import { EventPhotoGallery } from './EventPhotoGallery'

export interface EventSectionTabsProps {
  event: PublicEventDetail
}

/**
 * The tab bar of the legacy preview page: Speakers, Sponsors and Photo Gallery, one section at a time. A tab shows only when the event has something in it (the API leaves a section out
 * when its module is off), and nothing is drawn when the event has none.
 */
export function EventSectionTabs({ event }: EventSectionTabsProps) {
  //#region States
  const tabs = sectionTabs(event)
  const [chosen, setChosen] = useState<EventSection | null>(null)
  const active: EventSection | undefined = tabs.find((tab) => tab.key === chosen)?.key ?? tabs[0]?.key
  //#endregion

  //#region Render
  return (
    <Show when={active !== undefined}>
      <Stack gap={4}>
        <Tabs id="tabsEventSections" items={tabs} value={active ?? 'speakers'} onChange={setChosen} />
        <Show when={active === 'speakers'}>
          <EventPeopleCards event={event} section="speakers" />
        </Show>
        <Show when={active === 'sponsors'}>
          <EventPeopleCards event={event} section="sponsors" />
        </Show>
        <Show when={active === 'photos'}>
          <EventPhotoGallery event={event} />
        </Show>
      </Stack>
    </Show>
  )
  //#endregion
}
