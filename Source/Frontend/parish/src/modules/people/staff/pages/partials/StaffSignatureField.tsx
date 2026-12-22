import { Trash2 } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { Button, ImagePreview, Icon } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { STAFF_SIGNATURE_LIMITS } from '../../validators/Staff.validator'

export interface StaffSignatureFieldProps {
  /** The stored signature file, or undefined / null while it loads or when the staff member has none. */
  saved: Blob | null | undefined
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
 * The signature of the staff form as one row: a small frame with the stored or chosen signature, and beside it, for a writer, the choice of a PNG or JPEG file (at most 1 MB). The
 * signature has its own calls (it is not part of the multipart save): on an edit the file is uploaded as soon as it is chosen and a stored signature can be removed; on an add the
 * file is kept and uploaded after the staff member is saved.
 */
export function StaffSignatureField({ saved, loading, pending, onPendingChange, canWrite, immediate, busy, onUpload, onRemove, pageTitle }: StaffSignatureFieldProps) {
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
  const preview = <ImagePreview id="imgStaffSignature" src={url} alt="Signature" loading={loading} aspect="thumb" fit="contain" />

  return (
    <Show when={canWrite} fallback={preview}>
      <Stack gap={3}>
          <FileDropzone
            id="fileStaffSignature"
            label="Upload Signature"
            value={pending ? [pending] : []}
            onChange={handleChange}
            extensions={STAFF_SIGNATURE_LIMITS.extensions}
            maxSizeMb={STAFF_SIGNATURE_LIMITS.maxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
            preview={preview}
          />
          <Show when={immediate && Boolean(saved)}>
            <Button id="btnRemoveStaffSignature" variant="danger" startIcon={<Icon as={Trash2} />} loading={busy} onClick={() => { void onRemove() }}>Remove Signature</Button>
          </Show>
        </Stack>
    </Show>
  )
  //#endregion
}
