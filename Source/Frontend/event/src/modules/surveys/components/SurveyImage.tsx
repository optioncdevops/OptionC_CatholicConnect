import type { ReactNode } from 'react'
import { Avatar, ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useSurveyImage } from '../hooks/useSurveys'

export interface SurveyImageProps {
  id: number
  title: string
  hasImage: boolean
}

/** The cover image of a survey as a small round picture of a list row: its file from the API, or the initials of the title when the survey has none. */
export function SurveyAvatar({ id, title, hasImage }: SurveyImageProps) {
  //#region Hooks
  const file = useSurveyImage(id, hasImage)
  const url = useObjectUrl(file.data)
  //#endregion

  //#region Render
  return <Avatar name={title} src={url} size="sm" />
  //#endregion
}

export interface SurveyImageTileProps extends SurveyImageProps {
  /** The remove button of the form; none when the survey cannot be changed. */
  actions?: ReactNode
}

/** The stored cover image of a survey in the form: its file from the API, or a placeholder when the survey has none. */
export function SurveyImageTile({ id, title, hasImage, actions }: SurveyImageTileProps) {
  //#region Hooks
  const file = useSurveyImage(id, hasImage)
  const url = useObjectUrl(file.data)
  //#endregion

  //#region Render
  return (
    <ImagePreview
      id={`imgSurveyCover${String(id)}`}
      src={url}
      alt={title}
      caption={hasImage ? 'Cover Image' : 'No Cover Image'}
      loading={hasImage && file.isLoading}
      aspect="banner"
      actions={actions}
    />
  )
  //#endregion
}
