import { useMemo } from 'react'
import { ArrowLeft, Users } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { FormActions } from '@app/components/form'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, PrimaryCard, Icon } from '@app/components/ui'
import type { ImportOutcome, ImportRowError } from '../../types/Attendee.types'
import { duplicateEmailText, importedText } from '../../utils/attendeeUtils'

export interface ImportResultStepProps {
  /** The title of the page: the title of the alerts (rule F-11). */
  pageTitle: string
  outcome: ImportOutcome
  /** Back to the upload step to choose another file (after a refusal). */
  onTryAgain: () => void
  /** Back to the attendee list. */
  onDone: () => void
}

/** Step 3 of the import: the imported count and the e-mail warning, or (after a 422) the API's message and the row errors in a table; nothing was imported then. */
export function ImportResultStep({ pageTitle, outcome, onTryAgain, onDone }: ImportResultStepProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<ImportRowError>[]>(() => [
    { id: 'row', header: 'Row', accessorKey: 'row' },
    { id: 'message', header: 'Message', accessorKey: 'message' },
  ], [])
  //#endregion

  //#region Render
  const { result, failureMessage, rowErrors } = outcome
  return (
    <PrimaryCard title="Result">
      <Stack gap={4}>
        <Show when={result}>
          <Alert tone="success" title={pageTitle}>{result ? importedText(result) : ''}</Alert>
          <Show when={result && duplicateEmailText(result)}>
            <Alert tone="warning" title={pageTitle}>{result ? duplicateEmailText(result) : ''}</Alert>
          </Show>
        </Show>
        <Show when={failureMessage}>
          <Alert tone="danger" title={pageTitle}>{failureMessage}</Alert>
        </Show>
        <Show when={rowErrors.length > 0}>
          <DataTable
            id="tblImportAttendeeErrors"
            columns={columns}
            data={rowErrors}
            getRowId={(row) => `${String(row.row)}-${row.message}`}
            searchable={false}
            columnMenu={false}
            emptyTitle="No Errors Found"
          />
        </Show>
        <FormActions variant="inline">
          <Show when={failureMessage}>
            <Button id="btnImportAttendeesTryAgain" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={onTryAgain}>Try Again</Button>
          </Show>
          <Button id="btnImportAttendeesDone" variant="primary" startIcon={<Icon as={Users} />} onClick={onDone}>View Attendees</Button>
        </FormActions>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
