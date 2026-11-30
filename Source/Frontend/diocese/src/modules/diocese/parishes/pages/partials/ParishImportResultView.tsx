import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { Badge } from '@app/components/ui'
import type { ParishImportError, ParishImportResult, ParishImportRow } from '../../types/Parish.types'

interface ParishImportResultViewProps {
  /** What the API read from the workbook (`ValidateParishImport`, or the body of a refused `CommitParishImport`). */
  result: ParishImportResult
}

/** The outcome of checking an import file: the three counts, every row with its status and, when there are problems, the list of errors (row, column, message). */
export function ParishImportResultView({ result }: ParishImportResultViewProps) {
  //#region Columns
  const rowColumns = useMemo<ColumnDef<ParishImportRow>[]>(() => [
    { id: 'rowNumber', header: 'Row', accessorKey: 'rowNumber' },
    { id: 'code', header: 'Parish Id', accessorFn: (row) => row.code ?? '-' },
    { id: 'name', header: 'Parish Name', accessorKey: 'name' },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => (row.isValid ? 'Valid' : 'Error'),
      cell: ({ row }) => <Badge tone={row.original.isValid ? 'success' : 'danger'} dot>{row.original.isValid ? 'Valid' : 'Error'}</Badge>,
    },
  ], [])

  const errorColumns = useMemo<ColumnDef<ParishImportError>[]>(() => [
    { id: 'rowNumber', header: 'Row', accessorKey: 'rowNumber' },
    { id: 'column', header: 'Column', accessorKey: 'column' },
    { id: 'message', header: 'Message', accessorKey: 'message' },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Grid cols={3}>
        <Fact id="txtImportTotalRows" label="Total Rows" value={result.totalRows} />
        <Fact id="txtImportValidRows" label="Valid Rows" value={result.validRows} />
        <Fact id="txtImportErrorRows" label="Rows With Errors" value={result.errorRows} />
      </Grid>
      <Show when={result.errors.length > 0}>
        <DataTable level="secondary"
          id="tblImportErrors"
          columns={errorColumns}
          data={result.errors}
          getRowId={(error) => `${String(error.rowNumber)}|${error.column}|${error.message}`}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Errors Found"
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
