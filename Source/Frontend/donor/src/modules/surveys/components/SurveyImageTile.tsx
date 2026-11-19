import { ImagePreview } from '@app/components/ui'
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
}

/** The image of a survey: fetched through `Survey/GetImage` (it needs the token) and shown as an object URL, or the no-image placeholder. */
export function SurveyImageTile({ surveyId, hasImage, caption, idSuffix = '' }: SurveyImageTileProps) {
  //#region Render
  const id = `imgSurvey${idToText(surveyId)}${idSuffix}`
  return hasImage ? <LoadedSurveyImage id={id} surveyId={surveyId} caption={caption} /> : <ImagePreview id={id} alt="No Image Available" caption={caption} />
  //#endregion
}

/** The fetched image (a separate component, so a survey without an image makes no call). */
function LoadedSurveyImage({ id, surveyId, caption }: { id: string; surveyId: number; caption: string }) {
  //#region Hooks
  const image = useSurveyImage(surveyId)
  const url = useObjectUrl(image.data)
  //#endregion

  //#region Render
  return <ImagePreview id={id} src={url} alt={caption} loading={image.isLoading} />
  //#endregion
}
