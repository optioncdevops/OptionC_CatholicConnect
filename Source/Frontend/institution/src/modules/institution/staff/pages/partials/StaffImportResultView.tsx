import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { Badge } from '@app/components/ui'
import type { StaffImportMessage, StaffImportResult, StaffImportRow } from '../../types/Staff.types'

interface StaffImportResultViewProps {
  /** What the API read from the workbook (`ValidateStaffImport`, or the body of a refused `CommitStaffImport`). */
  result: StaffImportResult
}

/** The check of an Import Staff file: the valid and error counts, every message (row, column, message) and every row with its status. */
export function StaffImportResultView({ result }: StaffImportResultViewProps) {
  //#region Columns
  const rowColumns = useMemo<ColumnDef<StaffImportRow>[]>(() => [
    { id: 'rowNumber', header: 'Row', accessorKey: 'rowNumber' },
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'role', header: 'Role', accessorKey: 'roleName' },
    { id: 'canSignIn', header: 'Can Sign In', accessorFn: (row) => (row.canSignIn ? 'Yes' : 'No') },
    {
      id: 'check',
      header: 'Check',
      accessorFn: (row) => (row.isValid ? 'OK' : 'Error'),
      cell: ({ row }) => <Badge tone={row.original.isValid ? 'success' : 'danger'} dot>{row.original.isValid ? 'OK' : 'Error'}</Badge>,
    },
  ], [])

  const messageColumns = useMemo<ColumnDef<StaffImportMessage>[]>(() => [
    { id: 'rowNumber', header: 'Row', accessorKey: 'rowNumber' },
    { id: 'column', header: 'Column', accessorKey: 'column' },
    { id: 'message', header: 'Message', accessorKey: 'message' },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Grid cols={3}>
        <Fact id="txtImportTotalRows" label="Rows" value={result.totalRows} />
        <Fact id="txtImportValidRows" label="Valid" value={result.validRows} />
        <Fact id="txtImportErrorRows" label="With Errors" value={result.errorRows} />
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
