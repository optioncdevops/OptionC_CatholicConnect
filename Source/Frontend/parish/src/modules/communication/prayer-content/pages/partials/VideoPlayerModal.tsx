import { X } from '@app/components/icons/fontAwesome'
import { StreamPlayer } from '@app/components/prayer'
import { Button, Icon, Modal } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { streamEmbedUrl } from '../../../livestream/utils/livestreamUtils'
import type { ParishVideoRow } from '../../types/PrayerContent.types'
import { durationLabel, videoKindLabel } from '../../utils/prayerContentUtils'

interface VideoPlayerModalProps {
  row: ParishVideoRow
  onClose: () => void
}

/** True when the video link can play inside the page (a YouTube address); any other link is opened in a new tab instead. */
export const canPlayInPage = (row: ParishVideoRow): boolean => streamEmbedUrl((row.videoUrl ?? '').trim()) !== ''

/** The video of a row playing inside the page, with its type, published date and length under the player. */
export function VideoPlayerModal({ row, onClose }: VideoPlayerModalProps) {
  //#region Render
  return (
    <Modal id="dlgParishVideoPlayer" open onClose={onClose} title={row.title} description={videoKindLabel(row.kind)} size="xl" footer={<Button id="btnCloseParishVideoPlayer" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>}>
      <StreamPlayer
        id="playerParishVideo"
        tag={videoKindLabel(row.kind)}
        title={row.title}
        detail={`Published On: ${formatDate(row.publishedOn)} · Length: ${durationLabel(row.durationSeconds)}`}
        embedUrl={streamEmbedUrl((row.videoUrl ?? '').trim())}
      />
    </Modal>
  )
  //#endregion
}
