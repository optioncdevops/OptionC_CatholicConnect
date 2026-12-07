import { Trash2 } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Row, Show, Stack } from '@app/components/layout'
import { Button, ImagePreview, Icon } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { PARISH_LOGO_LIMITS } from '../../validators/Parish.validator'

export interface ParishLogoFieldProps {
  /** The stored logo file, or undefined / null while it loads or when the parish has none. */
  saved: Blob | null | undefined
  loading: boolean
  /** The file chosen for a parish that is not saved yet; it is uploaded right after the first save. */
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
 * The logo of the parish form as one row: a small frame with the stored or chosen logo, and beside it, for a writer, the choice of a PNG or JPEG file (at most 1 MB). On an edit the
 * file is uploaded as soon as it is chosen and a stored logo can be removed; on an add the file is kept and uploaded after the parish is saved (the Priests form pattern).
 */
export function ParishLogoField({ saved, loading, pending, onPendingChange, canWrite, immediate, busy, onUpload, onRemove, pageTitle }: ParishLogoFieldProps) {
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
    <Row gap={4} align="start">
      <ImagePreview id="imgParishLogo" src={url} alt="Logo" loading={loading} aspect="thumb" fit="contain" />
      <Show when={canWrite}>
        <Stack gap={3}>
          <FileDropzone
            id="fileParishLogo"
            label="Upload Logo"
            value={pending ? [pending] : []}
            onChange={handleChange}
            extensions={PARISH_LOGO_LIMITS.extensions}
            maxSizeMb={PARISH_LOGO_LIMITS.maxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
          <Show when={immediate && Boolean(saved)}>
            <Button id="btnRemoveParishLogo" variant="danger" startIcon={<Icon as={Trash2} />} loading={busy} onClick={() => { void onRemove() }}>Remove Logo</Button>
          </Show>
        </Stack>
      </Show>
    </Row>
  )
  //#endregion
}
