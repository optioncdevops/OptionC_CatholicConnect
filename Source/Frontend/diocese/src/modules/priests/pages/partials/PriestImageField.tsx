import { Trash2 } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Row, Show, Stack } from '@app/components/layout'
import { Button, ImagePreview, Icon } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { PRIEST_FILE_LIMITS } from '../../validators/Priest.validator'

export interface PriestImageFieldProps {
  /** The caption and label ("Photo", "Signature"). */
  title: string
  /** The stem of the control ids ("PriestPhoto" gives `imgPriestPhoto`, `filePriestPhoto`, `btnRemovePriestPhoto`). */
  idStem: string
  /** The stored image file, or undefined while it loads or when the pastor has none. */
  saved: Blob | undefined
  /** Whether the pastor has a stored image (shows the Remove button). */
  hasSaved: boolean
  loading: boolean
  /** The file chosen for a pastor that is not saved yet; it is uploaded right after the first save. */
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
 * One image of the pastor form (the photo or the signature) as one row: a small square of the stored or chosen image with its upload area beside it and, for a writer, the choice of a PNG or JPEG file (at most 1 MB). On an edit the
 * file is uploaded as soon as it is chosen and a stored image can be removed; on an add the file is kept and uploaded after the pastor is saved.
 */
export function PriestImageField({ title, idStem, saved, hasSaved, loading, pending, onPendingChange, canWrite, immediate, busy, onUpload, onRemove, pageTitle }: PriestImageFieldProps) {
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
      <ImagePreview id={`img${idStem}`} src={url} alt={title} loading={loading} aspect="thumb" />
      <Show when={canWrite}>
      <Stack gap={3}>
        <FileDropzone
          id={`file${idStem}`}
          label={`Upload ${title}`}
          value={pending ? [pending] : []}
          onChange={handleChange}
          extensions={PRIEST_FILE_LIMITS.extensions}
          maxSizeMb={PRIEST_FILE_LIMITS.maxSizeMb}
          onReject={(message) => { notify.warning(pageTitle, message) }}
        />
        <Show when={immediate && hasSaved}>
          <Button id={`btnRemove${idStem}`} variant="danger" startIcon={<Icon as={Trash2} />} loading={busy} onClick={() => { void onRemove() }}>{`Remove ${title}`}</Button>
        </Show>
      </Stack>
      </Show>
    </Row>
  )
  //#endregion
}
