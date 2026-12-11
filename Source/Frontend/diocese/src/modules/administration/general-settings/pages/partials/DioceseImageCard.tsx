import { useState } from 'react'
import { UploadCloud } from '@app/components/icons/fontAwesome'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FileDropzone, FormActions } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { Button, Icon, ImagePreview, SecondaryCard } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { LOGO_FILE_LIMITS } from '../../validators/GeneralSetting.validator'

export interface DioceseImageCardProps {
  /** The card title and the image caption ("Diocese Logo", "Digital Signature"). */
  title: string
  /** The stem of the control ids ("Logo" gives `imgLogo`, `fileLogo`, `btnUploadLogo`). */
  idStem: string
  /** The stored image file, or undefined while it loads or when the diocese has none. */
  image: Blob | undefined
  loading: boolean
  canWrite: boolean
  uploading: boolean
  /** Sends the chosen file; the answer carries the API's message (rule F-11). */
  onUpload: (file: File) => Promise<ApiResult<null>>
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
}

/**
 * One single-image card of General Settings (the diocese logo or the digital signature): the stored image from the API and, for a writer, the choice of a
 * PNG or JPEG file (at most 1 MB) with an Upload button that replaces the stored one.
 */
export function DioceseImageCard({ title, idStem, image, loading, canWrite, uploading, onUpload, pageTitle }: DioceseImageCardProps) {
  //#region Hooks
  const url = useObjectUrl(image)
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  //#endregion

  //#region Handlers
  const handleUpload = async () => {
    const [file] = files
    if (!file) return
    try {
      notify.result(pageTitle, await onUpload(file))
      setFiles([])
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }
  //#endregion

  //#region Render
  return (
    <SecondaryCard
      title={title}
      footer={canWrite && files.length > 0 ? (
        <FormActions variant="inline">
          <Button id={`btnUpload${idStem}`} startIcon={<Icon as={UploadCloud} />} size="md" loading={uploading} onClick={() => { void handleUpload() }}>{`Upload ${title}`}</Button>
        </FormActions>
      ) : undefined}
    >
      <Stack gap={4}>
        <ImagePreview id={`img${idStem}`} src={url} alt={title} loading={loading} aspect="photo" />
        <Show when={canWrite}>
          <FileDropzone
            id={`file${idStem}`}
            label={`Upload ${title}`}
            value={files}
            onChange={(chosen) => { setFiles(chosen.slice(-1)) }}
            extensions={LOGO_FILE_LIMITS.extensions}
            maxSizeMb={LOGO_FILE_LIMITS.maxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
        </Show>
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}
