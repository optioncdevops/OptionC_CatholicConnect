import { Play, Video } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { CommonSwitch } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { StreamPlayer } from '@app/components/prayer'
import { Button, EmptyState, Icon } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { openInNewTab } from '@app/utilities/openInNewTab'
import type { LivestreamFeatured } from '../../types/Livestream.types'
import { useLivestreamReminder, useSaveLivestreamReminder } from '../../hooks/useLivestream'
import { LIVESTREAM_STATUS, LIVESTREAM_TEXT, featuredDetailLine, livestreamStatusLabel, streamEmbedUrl } from '../../utils/livestreamUtils'

interface LivestreamCardProps {
  pageTitle: string
  canWrite: boolean
  featured: LivestreamFeatured | null
}

/** The Parish Livestream card: the player panel with the status tag, the title, the presider and start time, and Watch Live or Watch Replay (each only where its address exists), then the Notify Me When We Go Live switch. */
export function LivestreamCard({ pageTitle, canWrite, featured }: LivestreamCardProps) {
  //#region Hooks
  const reminder = useLivestreamReminder()
  const saveReminder = useSaveLivestreamReminder()
  //#endregion

  //#region Handlers
  const changeReminder = (isOn: boolean) => {
    saveReminder.mutate({ isOn }, {
      onSuccess: (result) => { notify.result(pageTitle, result) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }
  //#endregion

  //#region Render
  const status = featured ? livestreamStatusLabel(featured.status) : ''
  const isLive = featured?.status === LIVESTREAM_STATUS.live
  const watchUrl = featured?.streamUrl !== '' ? featured?.streamUrl : featured?.replayUrl
  return (
    <Card id="cardParishLivestream" title="Parish Livestream" icon={<Icon as={Video} />} header="band">
      <Stack gap={3}>
        <Show when={featured === null}>
          <EmptyState title="No Broadcast" description={LIVESTREAM_TEXT.noFeatured} icon={<Icon as={Video} />} />
        </Show>
        <Show when={featured}>
          {featured ? (
            <StreamPlayer
              id="playerLivestream"
              embedUrl={watchUrl ? streamEmbedUrl(watchUrl) : undefined}
              tag={status.toUpperCase()}
              live={featured.streamUrl !== ''}
              title={featured.title}
              detail={featuredDetailLine(featured)}
              note={featured.streamUrl !== '' ? undefined : (isLive ? LIVESTREAM_TEXT.liveNoLink : LIVESTREAM_TEXT.reminderUpcoming)}
              action={watchUrl ? (
                <Button id="btnWatchLive" size="sm" variant="outline" startIcon={<Icon as={Play} />} onClick={() => { openInNewTab(watchUrl) }}>{featured.streamUrl !== '' ? 'Watch Live' : 'Watch Replay'}</Button>
              ) : undefined}
            />
          ) : null}
        </Show>
        <CommonSwitch
          name="chkLivestreamReminder"
          label="Notify Me When We Go Live"
          helperText={isLive ? LIVESTREAM_TEXT.reminderWhileLive : LIVESTREAM_TEXT.reminderUpcoming}
          checked={reminder.data?.isOn ?? false}
          disabled={!canWrite || reminder.isLoading || saveReminder.isPending}
          onCheckedChange={changeReminder}
        />
      </Stack>
    </Card>
  )
  //#endregion
}
