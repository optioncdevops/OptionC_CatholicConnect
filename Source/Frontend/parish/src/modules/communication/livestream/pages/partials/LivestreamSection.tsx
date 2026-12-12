import { errorMessage } from '@app/api/unwrapEnvelope'
import { Show, Stack, Text } from '@app/components/layout'
import { SplitGrid } from '@app/components/prayer'
import { Alert, Skeleton } from '@app/components/ui'
import { useLivestream } from '../../hooks/useLivestream'
import type { LivestreamVideo } from '../../types/Livestream.types'
import { HomiliesCard } from './HomiliesCard'
import { LivestreamCard } from './LivestreamCard'
import { UpcomingBroadcastsCard } from './UpcomingBroadcastsCard'
import { VideosCard } from './VideosCard'

interface LivestreamSectionProps {
  pageTitle: string
  canWrite: boolean
}

/**
 * The Livestream & Videos menu on one page: the Parish Livestream player and the upcoming broadcasts on the wide side, the Recorded Homilies on the narrow side, and the Faith Formation Videos below.
 * The adoration hours live on the Today tab.
 */
export function LivestreamSection({ pageTitle, canWrite }: LivestreamSectionProps) {
  //#region Hooks
  const livestream = useLivestream()
  //#endregion

  //#region Render
  const data = livestream.data
  const hasBroadcasts = Boolean(data?.featured) || (data?.upcoming.length ?? 0) > 0
  const hasHomilies = (data?.homilies.length ?? 0) > 0
  // The Videos card lists every video of the parish: the faith formation videos and the recorded homilies (a homily is a video the admin added with a link).
  const allVideos: LivestreamVideo[] = [
    ...(data?.videos ?? []),
    ...(data?.homilies ?? []).map((item): LivestreamVideo => ({ id: item.id, title: item.title, category: 'Recorded Homily', durationSeconds: item.durationSeconds, videoUrl: item.videoUrl, progress: 0 })),
  ]
  const hasVideos = allVideos.length > 0
  const empty = !livestream.isLoading && !livestream.error && !hasBroadcasts && !hasHomilies && !hasVideos

  return (
    <Stack gap={4}>
      <Show when={livestream.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(livestream.error)}</Alert>
      </Show>
      <Show when={livestream.isLoading}>
        <Skeleton height="lg" />
      </Show>
      <Show when={empty}>
        <Text id="txtNoLivestreamContent" tone="muted">No livestreams, recordings or videos are available yet.</Text>
      </Show>
      {!livestream.isLoading && !livestream.error && data ? (
        <>
          <SplitGrid
            main={(
              <>
                <LivestreamCard pageTitle={pageTitle} canWrite={canWrite} featured={data.featured} />
                <UpcomingBroadcastsCard upcoming={data.upcoming} />
              </>
            )}
            side={<HomiliesCard homilies={data.homilies} />}
          />
          <Show when={hasVideos}>
            <VideosCard pageTitle={pageTitle} videos={allVideos} />
          </Show>
        </>
      ) : null}
    </Stack>
  )
  //#endregion
}
