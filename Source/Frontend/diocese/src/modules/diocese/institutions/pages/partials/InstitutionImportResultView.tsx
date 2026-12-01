import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { Badge } from '@app/components/ui'
import type { InstitutionImportMessage, InstitutionImportResult, InstitutionImportRow } from '../../types/Institution.types'

interface InstitutionImportResultViewProps {
  /** What the API read from the workbook (`ValidateInstitutionImport`, or the body of a refused `CommitInstitutionImport`). */
  result: InstitutionImportResult
}

/** The check of an import file (prototype page 5, step 3): the valid, error and similar-name counts, every row with its status, and the messages (row, column, message). */
export function InstitutionImportResultView({ result }: InstitutionImportResultViewProps) {
  //#region Columns
  const rowColumns = useMemo<ColumnDef<InstitutionImportRow>[]>(() => [
    { id: 'rowNumber', header: 'Row', accessorKey: 'rowNumber' },
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'type', header: 'Type', accessorKey: 'typeName' },
    { id: 'ownedBy', header: 'Owned By', accessorKey: 'ownedBy' },
    {
      id: 'check',
      header: 'Check',
      accessorFn: (row) => (!row.isValid ? 'Error' : row.hasWarning ? 'Similar' : 'OK'),
      cell: ({ row }) => {
        const tone = !row.original.isValid ? 'danger' : row.original.hasWarning ? 'warning' : 'success'
        return <Badge tone={tone} dot>{!row.original.isValid ? 'Error' : row.original.hasWarning ? 'Similar' : 'OK'}</Badge>
      },
    },
  ], [])

  const messageColumns = useMemo<ColumnDef<InstitutionImportMessage>[]>(() => [
    { id: 'rowNumber', header: 'Row', accessorKey: 'rowNumber' },
    { id: 'column', header: 'Column', accessorKey: 'column' },
    {
      id: 'kind',
      header: 'Kind',
      accessorFn: (message) => (message.isWarning ? 'Warning' : 'Error'),
      cell: ({ row }) => <Badge tone={row.original.isWarning ? 'warning' : 'danger'}>{row.original.isWarning ? 'Warning' : 'Error'}</Badge>,
    },
    { id: 'message', header: 'Message', accessorKey: 'message' },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Grid cols={3}>
        <Fact id="txtImportValidRows" label="Valid" value={result.validRows} />
        <Fact id="txtImportErrorRows" label="With Errors" value={result.errorRows} />
        <Fact id="txtImportWarningRows" label="Similar Name Warnings" value={result.warningRows} />
      </Grid>
      <Show when={result.messages.length > 0}>
        <DataTable level="secondary"
          id="tblImportMessages"
          columns={messageColumns}
          data={result.messages}
          getRowId={(message) => `${String(message.rowNumber)}|${message.column}|${message.message}`}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Messages"
        />
      </Show>
      <DataTable level="secondary"
        id="tblImportRows"
        columns={rowColumns}
        data={result.rows}
        getRowId={(row) => String(row.rowNumber)}
        searchable={false}
        columnMenu={false}
        emptyTitle="No Rows Found"
      />
    </Stack>
  )
  //#endregion
}
