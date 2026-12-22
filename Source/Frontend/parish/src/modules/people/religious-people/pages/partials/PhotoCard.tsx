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
  /** The id of the saved person; omitted on an add, where the chosen file waits in `pending` until the form is saved. */
  id?: number
  name: string
  /** Add only: the chosen file, kept by the form and uploaded right after the first save. */
  pending?: File
  onPendingChange?: (file: File | undefined) => void
  /** Whether the person had a photo when the form opened; the card follows its own uploads and removals from there. */
  hasPhoto: boolean
  canWrite: boolean
  pageTitle: string
}

/**
 * The photo of a person: on an edit the current photo, an upload that replaces it at once (PNG or JPEG, at most 1 MB) and a removal; on an add the chosen file waits for the first save. The photo is not
 * part of the form's save; the file travels by its own endpoint and the browser never receives a file path.
 */
export function PhotoCard({ kind, id, name, pending, onPendingChange, hasPhoto: hadPhoto, canWrite, pageTitle }: PhotoCardProps) {
  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [confirmRemove, setConfirmRemove] = useState(false)
  const [hasPhoto, setHasPhoto] = useState(hadPhoto)
  //#endregion

  //#region Hooks
  const saved = useReligiousPersonPhoto(kind, id ?? 0, hasPhoto)
  const savedUrl = useObjectUrl(id === undefined ? pending : saved.data)
  const upload = useUploadReligiousPhoto(kind)
  const remove = useRemoveReligiousPhoto(kind)
  //#endregion

  //#region Handlers
  const send = () => {
    const file = files[0]
    if (!file || id === undefined) return
    const problem = validateReligiousPhoto(file)
    if (problem) { notify.error(pageTitle, problem); return }
    upload.mutate({ id, photo: file }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setFiles([]); setHasPhoto(true) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const choose = (chosen: File[]) => {
    setFiles(chosen)
    if (id !== undefined) return
    const file = chosen[0]
    const problem = file ? validateReligiousPhoto(file) : undefined
    if (problem) { notify.error(pageTitle, problem); setFiles([]); return }
    onPendingChange?.(file)
  }

  const confirm = () => {
    if (id === undefined) return
    remove.mutate(id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemove(false); setHasPhoto(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemove(false) },
    })
  }
  //#endregion

  //#region Render
  const avatar = <Avatar name={name.trim()} src={id === undefined ? (pending ? savedUrl : undefined) : hasPhoto ? savedUrl : undefined} size="lg" />

  return (
    <Stack gap={4}>
      <Show when={canWrite} fallback={avatar}>
        <FileDropzone id="filePhoto" label="Upload Photo" value={files} onChange={choose} extensions={RELIGIOUS_FILE_LIMITS.extensions} maxSizeMb={RELIGIOUS_FILE_LIMITS.maxSizeMb} onReject={(message) => { notify.error(pageTitle, message) }} preview={avatar} />
        <Row gap={2}>
          <Show when={id !== undefined}>
          <Button id="btnUploadPhoto" startIcon={<Icon as={Upload} />} disabled={files.length === 0} loading={upload.isPending} onClick={send}>Upload Photo</Button>
          </Show>
          <Show when={hasPhoto}>
            <Button id="btnRemovePhoto" variant="outline" startIcon={<Icon as={Trash2} />} onClick={() => { setConfirmRemove(true) }}>Remove Photo</Button>
          </Show>
        </Row>
      </Show>
      <ConfirmDialog
        id="dlgRemovePhoto"
        open={confirmRemove}
        title="Remove Photo"
        message="Are you sure to remove this Photo? This cannot be undone."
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
