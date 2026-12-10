import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Trash2 } from '@app/components/icons/fontAwesome'
import { Show, Stack } from '@app/components/layout'
import { Avatar, Button, Icon } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { STAFF_FILE_LIMITS } from '../../validators/Staff.validator'

export interface StaffImageFieldProps {
  /** The staff member's name: the initials of the round preview when there is no photo. */
  name: string
  /** The stored image file, or undefined while it loads or when the staff member has none. */
  saved: Blob | undefined
  /** Whether the staff member has a stored photo (Remove then deletes it). */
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
 * The photo of the Add Staff and Edit Staff page, in the shared photo upload look of the other apps (Parish Staff): the round preview (the stored or chosen image, the initials when there is
 * none) at the start of a drop area with Browse, and Remove Photo under it for a stored photo (a PNG or JPEG file of at most 1 MB). A reader sees the preview only.
 * On an edit the file is uploaded as soon as it is chosen and Remove Photo deletes the stored photo; on an add the file is kept and uploaded after the staff member is saved.
 */
export function StaffImageField({ name, saved, hasSaved, loading, pending, onPendingChange, canWrite, immediate, busy, onUpload, onRemove, pageTitle }: StaffImageFieldProps) {
  //#region Hooks
  const url = useObjectUrl(pending ?? saved)
  //#endregion

  //#region Handlers
  const handleChange = (files: File[]) => {
    const file = files[0]
    if (!file) {
      // The file list's own remove button: the chosen file is dropped.
      if (pending) onPendingChange(undefined)
      return
    }
    if (busy) return
    if (immediate) void onUpload(file)
    else onPendingChange(file)
  }

  const handleRemove = () => {
    if (pending) onPendingChange(undefined)
    else void onRemove()
  }
  //#endregion

  //#region Render
  return (
    <Show when={canWrite} fallback={<Avatar name={name} src={loading ? undefined : url} size="lg" />}>
      <Stack gap={2}>
        <FileDropzone
          id="fileStaffPhoto"
          label="Upload Photo"
          value={pending ? [pending] : []}
          onChange={handleChange}
          extensions={STAFF_FILE_LIMITS.extensions}
          maxSizeMb={STAFF_FILE_LIMITS.maxSizeMb}
          onReject={(message) => { notify.warning(pageTitle, message) }}
          preview={<Avatar name={name} src={loading ? undefined : url} size="lg" />}
        />
        <Show when={immediate && hasSaved && !pending}>
          <Button id="btnRemovePhoto" variant="outline" startIcon={<Icon as={Trash2} />} disabled={busy} onClick={handleRemove}>Remove Photo</Button>
        </Show>
      </Stack>
    </Show>
  )
  //#endregion
}