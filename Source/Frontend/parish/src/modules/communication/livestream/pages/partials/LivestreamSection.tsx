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
 * The Livestream & Videos menu on one page: the Parish Livestream player and the Upcoming Broadcasts (presider, start and tag of each, shown when there are any) on the wide side (the player only when a broadcast is scheduled or live) and the Recorded Homilies on the narrow side (the full width when there is no
 * broadcast), and the Faith Formation Videos below.
 * The adoration hours live on the Today tab.
 */
export function LivestreamSection({ pageTitle, canWrite }: LivestreamSectionProps) {
  //#region Hooks
  const livestream = useLivestream()
  //#endregion

  //#region Render
  const data = livestream.data
  const hasUpcoming = (data?.upcoming.length ?? 0) > 0
  const hasBroadcasts = Boolean(data?.featured) || hasUpcoming
  const hasHomilies = (data?.homilies.length ?? 0) > 0
  // The Videos card lists the other videos of the parish; a recorded homily shows only in the Recorded Homilies card.
  const allVideos: LivestreamVideo[] = data?.videos ?? []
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
          {data.featured ? (
            <SplitGrid
              main={(
                <>
                  <LivestreamCard pageTitle={pageTitle} canWrite={canWrite} featured={data.featured} />
                  <Show when={hasUpcoming}><UpcomingBroadcastsCard upcoming={data.upcoming} /></Show>
                </>
              )}
              side={<HomiliesCard homilies={data.homilies} />}
            />
          ) : (
            <>
              <Show when={hasUpcoming}><UpcomingBroadcastsCard upcoming={data.upcoming} /></Show>
              <HomiliesCard homilies={data.homilies} />
            </>
          )}
          <Show when={hasVideos}>
            <VideosCard pageTitle={pageTitle} videos={allVideos} />
          </Show>
        </>
      ) : null}
    </Stack>
  )
  //#endregion
}
