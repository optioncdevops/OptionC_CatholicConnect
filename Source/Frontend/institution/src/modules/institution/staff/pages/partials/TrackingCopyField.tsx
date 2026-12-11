import { CommonCheckbox, FileDropzone } from '@app/components/formControls'
import { Show, Stack, Text } from '@app/components/layout'
import { STAFF_TRACKING_FILE_LIMITS, validateStaffTrackingFile } from '../../validators/StaffTracking.validator'

export interface TrackingCopyFieldProps {
  /** Id prefix of the controls (`fileSafeEnvironment`, `chkRemoveSafeEnvironmentCopy`). */
  id: string
  /** The client's name of the stored copy, if any. */
  storedName: string | null | undefined
  file: File | undefined
  onFileChange: (file: File | undefined) => void
  removeFile: boolean
  onRemoveFileChange: (remove: boolean) => void
  /** Reports a refused file (wrong type, too large) under the dialog's title. */
  onReject: (message: string) => void
}

/** The copy of a safe-environment record or a credential: a new PDF, JPEG or PNG (at most 5 MB) replaces the stored one; Remove Copy clears it on save. */
export function TrackingCopyField({ id, storedName, file, onFileChange, removeFile, onRemoveFileChange, onReject }: TrackingCopyFieldProps) {
  //#region Handlers
  const handleFiles = (files: File[]) => {
    const chosen = files[0]
    const problem = validateStaffTrackingFile(chosen)
    if (problem) { onReject(problem); return }
    onFileChange(chosen)
    if (chosen) onRemoveFileChange(false)
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={2}>
      <Show when={storedName}>
        <Text id={`txt${id}Stored`} tone="muted">{`Stored Copy: ${storedName ?? ''}`}</Text>
        <CommonCheckbox name={`chk${id}Remove`} label="Remove Copy" checked={removeFile} disabled={file !== undefined} onCheckedChange={(checked) => { onRemoveFileChange(checked) }} />
      </Show>
      <FileDropzone
        id={`file${id}`}
        label={storedName ? 'Replace Copy' : 'Copy'}
        value={file ? [file] : []}
        onChange={handleFiles}
        extensions={STAFF_TRACKING_FILE_LIMITS.extensions}
        maxSizeMb={STAFF_TRACKING_FILE_LIMITS.maxSizeMb}
        onReject={onReject}
      />
    </Stack>
  )
  //#endregion
}
