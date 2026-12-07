import { Trash2 } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { Avatar, Button, Icon, ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { STAFF_FILE_LIMITS } from '../../validators/Staff.validator'

export interface StaffImageFieldProps {
  /** The caption and label ("Photo", "Signature"). */
  title: string
  /** The stem of the control ids ("StaffPhoto" gives `fileStaffPhoto`, `btnRemoveStaffPhoto`; "StaffSignature" also `imgStaffSignature`). */
  idStem: string
  /** True for the photo: shown as an avatar; false for the signature: shown whole in a small frame. */
  avatar?: boolean
  /** The stored image file, or undefined / null while it loads or when the staff member has none. */
  saved: Blob | null | undefined
  /** Whether the staff member has a stored image (shows the Remove button). */
  hasSaved: boolean
  loading: boolean
  /** The file chosen for a staff member that is not saved yet; it is uploaded right after the first save. */
  pending: File | undefined
  onPendingChange: (file: File | undefined) => void
  canWrite: boolean
  /** True on an edit: a chosen file is sent at once; false on an add: it waits for the save. */
  immediate: boolean
  busy: boolean
  onUpload: (file: File) => Promise<void>
  onRemove: () => Promise<void>
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
}

/**
 * One image of the staff form (the photo or the signature): the stored or the chosen image and, for a writer, the choice of a PNG or JPEG file (at most 1 MB). On an edit the file is
 * uploaded as soon as it is chosen and a stored image can be removed; on an add the file is kept and uploaded after the staff member is saved.
 */
export function StaffImageField({ title, idStem, avatar = false, saved, hasSaved, loading, pending, onPendingChange, canWrite, immediate, busy, onUpload, onRemove, pageTitle }: StaffImageFieldProps) {
  //#region Hooks
  const url = useObjectUrl(pending ?? saved)
  //#endregion

  //#region Handlers
  const handleChange = (chosen: File[]) => {
    const file = chosen.at(-1)
    if (!file) {
      onPendingChange(undefined)
      return
    }
    if (immediate) void onUpload(file)
    else onPendingChange(file)
  }
  //#endregion

  //#region Render
  const preview = avatar
    ? <Avatar name={`Staff ${title}`} src={loading ? undefined : url} size="lg" />
    : <ImagePreview id={`img${idStem}`} src={url} alt={title} loading={loading} aspect="thumb" fit="contain" />
  return (
    <Stack gap={2}>
      <Show when={!canWrite}>
        {preview}
      </Show>
      <Show when={canWrite}>
        <FileDropzone
          id={`file${idStem}`}
          label={`Upload ${title}`}
          preview={preview}
          value={pending ? [pending] : []}
          onChange={handleChange}
          extensions={STAFF_FILE_LIMITS.extensions}
          maxSizeMb={STAFF_FILE_LIMITS.maxSizeMb}
          onReject={(message) => { notify.warning(pageTitle, message) }}
        />
        <Show when={immediate && hasSaved}>
          <Button id={`btnRemove${idStem}`} variant="danger" startIcon={<Icon as={Trash2} />} loading={busy} onClick={() => { void onRemove() }}>{`Remove ${title}`}</Button>
        </Show>
      </Show>
    </Stack>
  )
  //#endregion
}
