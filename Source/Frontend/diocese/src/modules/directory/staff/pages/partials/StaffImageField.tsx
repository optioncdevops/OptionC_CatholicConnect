import { Trash2 } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { Avatar, Button, Icon } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { STAFF_FILE_LIMITS } from '../../validators/Staff.validator'

export interface StaffImageFieldProps {
  /** The stored image file, or undefined while it loads or when the staff member has none. */
  saved: Blob | undefined
  /** Whether the staff member has a stored photo (shows the Remove button). */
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
 * The photo of the staff form: the stored or the chosen image and, for a writer, the choice of a PNG or JPEG file (at most 1 MB). On an edit the file is uploaded as soon as it is
 * chosen and a stored photo can be removed; on an add the file is kept and uploaded after the staff member is saved.
 */
export function StaffImageField({ saved, hasSaved, loading, pending, onPendingChange, canWrite, immediate, busy, onUpload, onRemove, pageTitle }: StaffImageFieldProps) {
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
  return (
    <Stack gap={2}>
      <Show when={!canWrite}>
        <Avatar name="Staff Photo" src={loading ? undefined : url} size="lg" />
      </Show>
      <Show when={canWrite}>
        <FileDropzone
          id="fileStaffPhoto"
          label="Upload Photo"
          preview={<Avatar name="Staff Photo" src={loading ? undefined : url} size="lg" />}
          value={pending ? [pending] : []}
          onChange={handleChange}
          extensions={STAFF_FILE_LIMITS.extensions}
          maxSizeMb={STAFF_FILE_LIMITS.maxSizeMb}
          onReject={(message) => { notify.warning(pageTitle, message) }}
        />
        <Show when={immediate && hasSaved}>
          <Button id="btnRemoveStaffPhoto" variant="danger" startIcon={<Icon as={Trash2} />} loading={busy} onClick={() => { void onRemove() }}>Remove Photo</Button>
        </Show>
      </Show>
    </Stack>
  )
  //#endregion
}
