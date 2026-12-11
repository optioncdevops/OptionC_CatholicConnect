import { PageHeader, Stack } from '@app/components/layout'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { LivestreamVideosSection } from './partials/LivestreamVideosSection'

const PAGE_TITLE = 'Livestream & Videos'

/** The Livestream & Videos menu of Worship & Scheduling: the part of the Prayer Content administration that has a menu of its own. */
export default function LivestreamVideosPage() {
  //#region Hooks
  const access = useFeatureAccess('/prayer-livestream-videos')
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <LivestreamVideosSection pageTitle={PAGE_TITLE} canWrite={access.canWrite} />
    </Stack>
  )
  //#endregion
}
