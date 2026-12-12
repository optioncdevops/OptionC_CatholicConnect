import { useState } from 'react'
import { Video } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Grid, Show, Stack, Text } from '@app/components/layout'
import { PillButton, PillGroup, VideoTile } from '@app/components/prayer'
import { Icon } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { intToText } from '@app/utilities/valueConvert'
import { useSaveVideoProgress } from '../../hooks/useLivestream'
import type { LivestreamVideo } from '../../types/Livestream.types'
import { LIVESTREAM_TEXT, VIDEO_CATEGORY_ALL, VIDEO_PROGRESS, formatDuration, videoCategories, videoCategoryKey, videoProgressLabel, videoThumbnailUrl, videosOfCategory } from '../../utils/livestreamUtils'

interface VideosCardProps {
  pageTitle: string
  videos: LivestreamVideo[]
}

/** The Faith Formation Videos card: category pills (client-side filter), then one tile per video with its length and a progress strip; choosing a tile opens the video and records continue watching. */
export function VideosCard({ pageTitle, videos }: VideosCardProps) {
  //#region Hooks
  const save = useSaveVideoProgress()
  //#endregion

  //#region States
  const [category, setCategory] = useState(VIDEO_CATEGORY_ALL)
  //#endregion

  //#region Handlers
  const record = (video: LivestreamVideo, status: number) => {
    save.mutate({ id: video.id, status }, {
      onSuccess: (result) => { notify.result(pageTitle, result) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const play = (video: LivestreamVideo) => {
    if (video.videoUrl !== '') openInNewTab(video.videoUrl)
    if (video.progress !== VIDEO_PROGRESS.watched) record(video, VIDEO_PROGRESS.continueWatching)
  }
  //#endregion

  //#region Render
  const categories = videoCategories(videos)
  const active = categories.includes(category) ? category : VIDEO_CATEGORY_ALL
  const shown = videosOfCategory(videos, active)
  return (
    <Card
      id="cardFaithFormationVideos"
      title="Faith Formation Videos"
      icon={<Icon as={Video} />}
      header="band"
      actions={categories.length > 2 ? (
        <PillGroup>
          {categories.map((item) => (
            <PillButton key={item} id={`btnVideoCategory${videoCategoryKey(item)}`} pressed={item === active} onClick={() => { setCategory(item) }}>{item}</PillButton>
          ))}
        </PillGroup>
      ) : undefined}
    >
      <Stack gap={3}>
        <Show when={shown.length === 0}>
          <Text id="txtNoVideos" tone="muted">{LIVESTREAM_TEXT.noVideos}</Text>
        </Show>
        <Grid cols={4} gap={3}>
          {shown.map((video, index) => (
            <VideoTile
              key={video.id}
              id={`cardVideo${intToText(video.id)}`}
              title={video.title}
              caption={[video.category, video.progress === VIDEO_PROGRESS.none ? '' : videoProgressLabel(video.progress)].filter((part) => part !== '').join(' · ')}
              duration={formatDuration(video.durationSeconds)}
              progress={video.progress === VIDEO_PROGRESS.watched ? 100 : undefined}
              tint={index}
              thumbnailUrl={videoThumbnailUrl(video.videoUrl)}
              onClick={() => { play(video) }}
            />
          ))}
        </Grid>
      </Stack>
    </Card>
  )
  //#endregion
}
