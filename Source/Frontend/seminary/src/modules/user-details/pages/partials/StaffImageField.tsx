import { notify } from '@app/components/feedback'
import { PhotoPicker } from '@app/components/formControls'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { STAFF_FILE_LIMITS } from '../../validators/Staff.validator'

export interface StaffImageFieldProps {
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
 * The photo of the Add Staff and Edit Staff page: a square frame with the stored or the chosen image (a placeholder when there is none) and, for a writer, Browse and Remove links
 * (a PNG or JPEG file of at most 1 MB). On an edit the file is uploaded as soon as it is chosen and Remove deletes the stored photo; on an add the file is kept and uploaded after the
 * staff member is saved.
 */
export function StaffImageField({ saved, hasSaved, loading, pending, onPendingChange, canWrite, immediate, busy, onUpload, onRemove, pageTitle }: StaffImageFieldProps) {
  //#region Hooks
  const url = useObjectUrl(pending ?? saved)
  //#endregion

  //#region Handlers
  const handleSelect = (file: File) => {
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
    <PhotoPicker
      id="fileStaffPhoto"
      label="Upload Photo"
      alt="Staff Photo"
      src={loading ? undefined : url}
      extensions={STAFF_FILE_LIMITS.extensions}
      maxSizeMb={STAFF_FILE_LIMITS.maxSizeMb}
      disabled={!canWrite || busy}
      onSelect={handleSelect}
      onRemove={canWrite && (pending !== undefined || (immediate && hasSaved)) ? handleRemove : undefined}
      onReject={(message) => { notify.warning(pageTitle, message) }}
    />
  )
  //#endregion
}