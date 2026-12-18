import { useState } from 'react'
import { Video, Play } from '@app/components/icons/fontAwesome'
import { Stack } from '@app/components/layout'
import { Icon, TabPanel, Tabs, type TabItem } from '@app/components/ui'
import { LivestreamEventsSection } from './LivestreamEventsSection'
import { ParishVideosSection } from './ParishVideosSection'

type MediaTab = 'events' | 'videos'

const MEDIA_TABS: TabItem<MediaTab>[] = [
  { key: 'events', id: 'tabContentMediaEvents', label: 'Livestream Events', icon: <Icon as={Video} /> },
  { key: 'videos', id: 'tabContentMediaVideos', label: 'Videos', icon: <Icon as={Play} /> },
]

interface LivestreamVideosSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** Livestream & Videos in one menu with two tabs: the livestream events and the parish videos. */
export function LivestreamVideosSection({ pageTitle, canWrite }: LivestreamVideosSectionProps) {
  //#region States
  const [tab, setTab] = useState<MediaTab>('events')
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Tabs id="tabsContentMedia" items={MEDIA_TABS} value={tab} onChange={setTab} />
      <TabPanel tabsId="tabsContentMedia" tabKey={tab} tabId={MEDIA_TABS.find((item) => item.key === tab)?.id}>
        {tab === 'events' ? <LivestreamEventsSection pageTitle={pageTitle} canWrite={canWrite} /> : null}
        {tab === 'videos' ? <ParishVideosSection pageTitle={pageTitle} canWrite={canWrite} /> : null}
      </TabPanel>
    </Stack>
  )
  //#endregion
}
