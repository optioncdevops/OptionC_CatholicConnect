import { FileDropzone } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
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
    <div className="grid grid-cols-1 items-center gap-5 md:grid-cols-2">
      <div className="flex min-h-72 items-center justify-center rounded-xl border border-line bg-surface-muted/60 p-3">
        <Show when={chosen}>
          <ImagePreview id="imgSurveyPreview" src={previewUrl} alt={chosen?.name ?? 'Survey image'} caption="Selected image preview" aspect="square" fit="contain" className="w-full max-w-[14rem]" />
        </Show>
        <Show when={!chosen && surveyId > 0 && hasImage}>
          <SurveyImageTile surveyId={surveyId} hasImage={hasImage} caption="Current survey image" idSuffix="Saved" aspect="square" fit="contain" className="w-full max-w-[14rem]" />
        </Show>
        <Show when={!chosen && !(surveyId > 0 && hasImage)}>
          <ImagePreview id="imgSurveyPreview" alt="No survey image" caption="Survey image preview" aspect="square" fit="contain" className="w-full max-w-[14rem]" />
        </Show>
      </div>
      <div className="flex min-h-80 items-center px-1 sm:px-6">
        <Stack gap={3} className="w-full">
          <Show when={!disabled}>
            <FileDropzone id="fileSurveyImage" label="Survey image (optional)" hint="PNG, JPG, or GIF · Up to 1 MB" value={files} onChange={onChange} extensions={SURVEY_FILE_LIMITS.extensions} maxSizeMb={SURVEY_FILE_LIMITS.maxSizeMb} error={error} dropzoneClassName="min-h-36" />
          </Show>
        </Stack>
      </div>
    </div>
  )
  //#endregion
}
