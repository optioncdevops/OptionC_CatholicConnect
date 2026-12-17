import { useState } from 'react'
import { Trash2, UploadCloud } from '@app/components/icons/fontAwesome'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FileDropzone, FormActions } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, ImagePreview, SecondaryCard } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { LOGO_FILE_LIMITS } from '../../validators/GeneralSetting.validator'

export interface DioceseImageCardProps {
  /** The card title and the image caption ("Diocese Logo", "Digital Signature"). */
  title: string
  /** The stem of the control ids ("Logo" gives `imgLogo`, `fileLogo`, `btnUploadLogo`, `btnRemoveLogo`, `dlgRemoveLogo`). */
  idStem: string
  /** The stored image file, or undefined while it loads or when the diocese has none. */
  image: Blob | undefined
  loading: boolean
  /** The diocese has this image (the API's `hasLogo` / `hasSignature`): Remove is offered. */
  hasImage: boolean
  canWrite: boolean
  uploading: boolean
  removing: boolean
  /** Sends the chosen file; the answer carries the API's message (rule F-11). */
  onUpload: (file: File) => Promise<ApiResult<null>>
  /** Removes the stored image and its file; the answer carries the API's message (rule F-11). */
  onRemove: () => Promise<ApiResult<null>>
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
}

/**
 * One single-image card of General Settings (the diocese logo or the digital signature): the stored image from the API and, for a writer, the choice of a
 * PNG or JPEG file (at most 1 MB) with an Upload button that replaces the stored one, and a Remove button that deletes the stored one after a confirmation.
 */
export function DioceseImageCard({ title, idStem, image, loading, hasImage, canWrite, uploading, removing, onUpload, onRemove, pageTitle }: DioceseImageCardProps) {
  //#region Hooks
  const url = useObjectUrl(image)
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [confirmRemove, setConfirmRemove] = useState(false)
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

  const handleRemove = async () => {
    try {
      notify.result(pageTitle, await onRemove())
    } catch (e) {
      notify.failure(pageTitle, e)
    }
    setConfirmRemove(false)
  }
  //#endregion

  //#region Render
  return (
    <SecondaryCard
      title={title}
      footer={canWrite && (files.length > 0 || hasImage) ? (
        <FormActions variant="inline">
          <Show when={files.length > 0}>
            <Button id={`btnUpload${idStem}`} startIcon={<Icon as={UploadCloud} />} size="md" loading={uploading} disabled={removing} onClick={() => { void handleUpload() }}>{`Upload ${title}`}</Button>
          </Show>
          <Show when={hasImage}>
            <Button id={`btnRemove${idStem}`} variant="outline" startIcon={<Icon as={Trash2} />} size="md" disabled={uploading || removing} onClick={() => { setConfirmRemove(true) }}>{`Remove ${title}`}</Button>
          </Show>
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
      <ConfirmDialog
        id={`dlgRemove${idStem}`}
        open={confirmRemove}
        title={`Remove ${title}`}
        message="Are you sure to remove this image? Its file is deleted and cannot be restored."
        recordName={title}
        confirmLabel="Remove"
        tone="danger"
        loading={removing}
        onConfirm={() => { void handleRemove() }}
        onCancel={() => { setConfirmRemove(false) }}
      />
    </SecondaryCard>
  )
  //#endregion
}
