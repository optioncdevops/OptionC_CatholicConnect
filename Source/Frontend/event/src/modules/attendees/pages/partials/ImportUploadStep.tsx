import { ArrowLeft, UploadCloud } from 'lucide-react'
import { notify } from '@app/components/feedback'
import { FileUpload, FormActions } from '@app/components/form'
import { Show, Stack } from '@app/components/layout'
import { Button, PrimaryCard, Icon } from '@app/components/ui'
import { ATTENDEE_FILE_LIMITS, validateImportFile } from '../../validators/Attendee.validator'

export interface ImportUploadStepProps {
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
  file: File | undefined
  onFileChange: (file: File | undefined) => void
  /** False for a Read Only role or a Completed event: the file can be chosen but not imported. */
  canChange: boolean
  importing: boolean
  onBack: () => void
  onImport: () => void
}

/** Step 2 of the import: choose the filled-in `.xlsx` (at most 2 MB) and import it; the API checks every row and imports all rows or none. */
export function ImportUploadStep({ pageTitle, file, onFileChange, canChange, importing, onBack, onImport }: ImportUploadStepProps) {
  //#region Handlers
  const importFile = () => {
    const problem = validateImportFile(file)
    if (problem) {
      notify.error(pageTitle, problem)
      return
    }
    onImport()
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard title="Upload" description={`An Excel file (.xlsx) of at most ${String(ATTENDEE_FILE_LIMITS.maxSizeMb)} MB and ${String(ATTENDEE_FILE_LIMITS.maxRows)} rows.`}>
      <Stack gap={4}>
        <FileUpload
          id="fileAttendeesImport"
          label="Attendees File"
          required
          value={file ? [file] : []}
          onChange={(files) => { onFileChange(files[0]) }}
          extensions={ATTENDEE_FILE_LIMITS.extensions}
          maxSizeMb={ATTENDEE_FILE_LIMITS.maxSizeMb}
          onReject={(message) => { notify.warning(pageTitle, message) }}
        />
        <FormActions variant="inline">
          <Button id="btnBackImportTemplate" variant="outline" startIcon={<Icon as={ArrowLeft} />} disabled={importing} onClick={onBack}>Back</Button>
          <Show when={canChange}>
            <Button id="btnImportAttendeesFile" variant="primary" startIcon={<Icon as={UploadCloud} />} loading={importing} onClick={importFile}>Import</Button>
          </Show>
        </FormActions>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
