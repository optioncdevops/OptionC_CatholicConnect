import type { ReactNode } from 'react'
import { Avatar, ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useSpeakerLogo } from '../hooks/useSpeakers'
import type { Speaker } from '../types/Speaker.types'
import { speakerName } from '../utils/speakerUtils'

export interface SpeakerLogoProps {
  eventId: number
  speaker: Speaker
}

/** The logo of a speaker as a small round picture of a list row: its file from the API, or the initials of the name when the speaker has none. */
export function SpeakerAvatar({ eventId, speaker }: SpeakerLogoProps) {
  //#region Hooks
  const file = useSpeakerLogo(eventId, speaker.id, speaker.logoFileName)
  const url = useObjectUrl(file.data)
  //#endregion

  //#region Render
  return <Avatar name={speakerName(speaker)} src={url} size="sm" />
  //#endregion
}

export interface SpeakerLogoTileProps extends SpeakerLogoProps {
  /** The remove button of the form; none when the speaker cannot be changed. */
  actions?: ReactNode
}

/** The stored logo of a speaker in the form: its file from the API, or a placeholder when the speaker has none. */
export function SpeakerLogoTile({ eventId, speaker, actions }: SpeakerLogoTileProps) {
  //#region Hooks
  const file = useSpeakerLogo(eventId, speaker.id, speaker.logoFileName)
  const url = useObjectUrl(file.data)
  //#endregion

  //#region Render
  return (
    <ImagePreview
      id={`imgSpeakerLogo${String(speaker.id)}`}
      src={url}
      alt={speakerName(speaker)}
      caption={speaker.logoFileName ? 'Speaker Photo' : 'No Photo'}
      loading={Boolean(speaker.logoFileName) && file.isLoading}
      aspect="square"
      actions={actions}
    />
  )
  //#endregion
}
