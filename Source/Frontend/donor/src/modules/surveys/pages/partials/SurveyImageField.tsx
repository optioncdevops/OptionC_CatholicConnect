import { FileDropzone } from '@app/components/formControls'
import { Grid, Show } from '@app/components/layout'
import { ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { SurveyImageTile } from '../../components/SurveyImageTile'
import { SURVEY_FILE_LIMITS } from '../../validators/Survey.validator'

interface SurveyImageFieldProps {
  /** The saved survey (0 while creating). */
  surveyId: number
  /** The saved survey has an image. */
  hasImage: boolean
  files: File[]
  onChange: (files: File[]) => void
  error?: string
  disabled: boolean
}

/**
 * The survey image of the editor (legacy `imageUpload` with preview): the chosen file previewed, else the saved image; one PNG, JPG or GIF of
 * at most 1 MB, uploaded by the page after the survey is saved.
 */
export function SurveyImageField({ surveyId, hasImage, files, onChange, error, disabled }: SurveyImageFieldProps) {
  //#region Hooks
  const chosen = files[0]
  const previewUrl = useObjectUrl(chosen)
  //#endregion

  //#region Render
  return (
    <Grid cols={2}>
      <Show
        when={chosen}
        fallback={surveyId > 0
          ? <SurveyImageTile surveyId={surveyId} hasImage={hasImage} caption="Survey Image" idSuffix="Saved" />
          : <ImagePreview id="imgSurveyPreview" alt="No Image Available" caption="Survey Image" />}
      >
        <ImagePreview id="imgSurveyPreview" src={previewUrl} alt={chosen?.name ?? 'Survey Image'} />
      </Show>
      <Show when={!disabled}>
        <FileDropzone id="fileSurveyImage" label="Survey Image" value={files} onChange={onChange} extensions={SURVEY_FILE_LIMITS.extensions} maxSizeMb={SURVEY_FILE_LIMITS.maxSizeMb} error={error} />
      </Show>
    </Grid>
  )
  //#endregion
}
