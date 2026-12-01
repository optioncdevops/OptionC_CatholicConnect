import { useState } from 'react'
import { UploadCloud, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileUpload } from '@app/components/form'
import { Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { useUploadPhotos } from '../../hooks/usePhotoGallery'
import { PHOTO_GALLERY_FILE_LIMITS, toUploadBatches, validatePhotoBatch } from '../../validators/PhotoGallery.validator'

export interface PhotoUploadModalProps {
  eventId: number
  /** How many photos the event holds now (at most 200 in all). */
  stored: number
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
  /** Called after the photos were saved, so the gallery can show the newest first. */
  onUploaded: () => void
  onClose: () => void
}

/**
 * The Upload Photo dialog of the gallery: up to 10 photos at once (PNG or JPEG, at most 5 MB each), sent in requests of at most 9 MB (the gateway
 * limit), one toast per request with the API's message. A refused request stops the upload and keeps the photos it did not send; when every photo is saved the dialog
 * closes and the gallery shows them.
 */
export function PhotoUploadModal({ eventId, stored, pageTitle, onUploaded, onClose }: PhotoUploadModalProps) {
  //#region Hooks
  const upload = useUploadPhotos()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [uploading, setUploading] = useState(false)
  //#endregion

  //#region Handlers
  const uploadAll = async () => {
    const problem = validatePhotoBatch(files, stored)
    if (problem) {
      notify.warning(pageTitle, problem)
      return
    }
    setUploading(true)
    let remaining = files
    for (const batch of toUploadBatches(files)) {
      try {
        notify.result(pageTitle, await upload.mutateAsync({ eventId, files: batch }))
        remaining = remaining.slice(batch.length)
      } catch (e) {
        notify.failure(pageTitle, e)
        break
      }
    }
    setFiles(remaining)
    setUploading(false)
    if (remaining.length < files.length) onUploaded()
    if (remaining.length === 0) onClose()
  }
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgUploadPhotos"
      open
      onClose={onClose}
      title="Upload Photo"
      size="lg"
      footer={(
        <>
          <Button id="btnUploadPhotos" startIcon={<Icon as={UploadCloud} />} loading={uploading} disabled={files.length === 0} onClick={() => { void uploadAll() }}>{files.length > 0 ? `Upload ${String(files.length)} Photo${files.length === 1 ? '' : 's'}` : 'Upload'}</Button>
          <Button id="btnCancelUploadPhotos" variant="outline" startIcon={<Icon as={X} />} onClick={onClose} disabled={uploading}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={4}>
        <FileUpload
          id="filePhotos"
          label="Photos"
          multiple
          value={files}
          onChange={setFiles}
          extensions={PHOTO_GALLERY_FILE_LIMITS.extensions}
          maxSizeMb={PHOTO_GALLERY_FILE_LIMITS.photoMaxSizeMb}
          onReject={(message) => { notify.warning(pageTitle, message) }}
        />
      </Stack>
    </Modal>
  )
  //#endregion
}
