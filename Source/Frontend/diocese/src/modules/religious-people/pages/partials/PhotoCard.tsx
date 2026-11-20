import { useState } from 'react'
import { Trash2, Upload } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Row, Show, Stack } from '@app/components/layout'
import { Avatar, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useReligiousPersonPhoto, useRemoveReligiousPhoto, useUploadReligiousPhoto } from '../../hooks/useReligiousPeople'
import type { ReligiousKind } from '../../types/ReligiousPerson.types'
import { RELIGIOUS_FILE_LIMITS, validateReligiousPhoto } from '../../validators/ReligiousPerson.validator'

export interface PhotoCardProps {
  kind: ReligiousKind
  id: number
  name: string
  /** Whether the person had a photo when the form opened; the card follows its own uploads and removals from there. */
  hasPhoto: boolean
  canWrite: boolean
  pageTitle: string
}

/**
 * The photo of a saved person (edit only): the current photo, an upload that replaces it at once (PNG or JPEG, at most 1 MB) and a removal. The photo is not
 * part of the form's save; the file travels by its own endpoint and the browser never receives a file path.
 */
export function PhotoCard({ kind, id, name, hasPhoto: hadPhoto, canWrite, pageTitle }: PhotoCardProps) {
  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [confirmRemove, setConfirmRemove] = useState(false)
  const [hasPhoto, setHasPhoto] = useState(hadPhoto)
  //#endregion

  //#region Hooks
  const saved = useReligiousPersonPhoto(kind, id, hasPhoto)
  const savedUrl = useObjectUrl(saved.data)
  const upload = useUploadReligiousPhoto(kind)
  const remove = useRemoveReligiousPhoto(kind)
  //#endregion

  //#region Handlers
  const send = () => {
    const file = files[0]
    if (!file) return
    const problem = validateReligiousPhoto(file)
    if (problem) { notify.error(pageTitle, problem); return }
    upload.mutate({ id, photo: file }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setFiles([]); setHasPhoto(true) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const confirm = () => {
    remove.mutate(id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemove(false); setHasPhoto(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemove(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Avatar name={name || pageTitle} src={hasPhoto ? savedUrl : undefined} size="lg" />
      <Show when={canWrite}>
        <FileDropzone id="filePhoto" label="Upload Photo" value={files} onChange={setFiles} extensions={RELIGIOUS_FILE_LIMITS.extensions} maxSizeMb={RELIGIOUS_FILE_LIMITS.maxSizeMb} onReject={(message) => { notify.error(pageTitle, message) }} />
        <Row gap={2}>
          <Button id="btnUploadPhoto" startIcon={<Icon as={Upload} />} disabled={files.length === 0} loading={upload.isPending} onClick={send}>Upload Photo</Button>
          <Show when={hasPhoto}>
            <Button id="btnRemovePhoto" variant="outline" startIcon={<Icon as={Trash2} />} onClick={() => { setConfirmRemove(true) }}>Remove Photo</Button>
          </Show>
        </Row>
      </Show>
      <ConfirmDialog
        id="dlgRemovePhoto"
        open={confirmRemove}
        title="Remove Photo"
        message="The Photo Will Be Removed. This Cannot Be Undone."
        confirmLabel="Remove"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirm}
        onCancel={() => { setConfirmRemove(false) }}
      />
    </Stack>
  )
  //#endregion
}
