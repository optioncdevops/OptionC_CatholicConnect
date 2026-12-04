import { ImagePreview, type ImagePreviewProps } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { idToText } from '@app/utilities/valueConvert'
import { useSurveyImage } from '../hooks/useSurveys'

interface SurveyImageTileProps {
  surveyId: number
  /** False when the survey has no image: the tile shows the no-image placeholder without a call. */
  hasImage: boolean
  /** The caption and accessible name of the tile. */
  caption: string
  /** Makes the id unique when the same survey is shown twice on a page (two events of the default survey). */
  idSuffix?: string
  aspect?: ImagePreviewProps['aspect']
  fit?: ImagePreviewProps['fit']
  className?: string
}

/** The image of a survey: fetched through `Survey/GetImage` (it needs the token) and shown as an object URL, or the no-image placeholder. */
export function SurveyImageTile({ surveyId, hasImage, caption, idSuffix = '', aspect, fit, className }: SurveyImageTileProps) {
  //#region Render
  const id = `imgSurvey${idToText(surveyId)}${idSuffix}`
  return hasImage
    ? <LoadedSurveyImage id={id} surveyId={surveyId} caption={caption} aspect={aspect} fit={fit} className={className} />
    : <ImagePreview id={id} alt="No Image Available" caption={caption} aspect={aspect} fit={fit} className={className} />
  //#endregion
}

/** The fetched image (a separate component, so a survey without an image makes no call). */
function LoadedSurveyImage({ id, surveyId, caption, aspect, fit, className }: { id: string; surveyId: number; caption: string; aspect?: ImagePreviewProps['aspect']; fit?: ImagePreviewProps['fit']; className?: string }) {
  //#region Hooks
  const image = useSurveyImage(surveyId)
  const url = useObjectUrl(image.data)
  //#endregion

  //#region Render
  return <ImagePreview id={id} src={url} alt={caption} loading={image.isLoading} aspect={aspect} fit={fit} className={className} />
  //#endregion
}
