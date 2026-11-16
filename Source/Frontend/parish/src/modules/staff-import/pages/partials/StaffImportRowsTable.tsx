import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, type TableState } from '@app/components/dataTable'
import { Stack, Text } from '@app/components/layout'
import { joinFilled } from '@app/utilities/valueConvert'
import type { ImportRowFilter, StaffImportRow } from '../../types/StaffImport.types'

interface StaffImportRowsTableProps {
  filter: ImportRowFilter
  /** Show the Staff Id column (the parish types its codes). */
  showCode: boolean
  rows: StaffImportRow[]
  total: number
  loading: boolean
  state: TableState
  onStateChange: (state: TableState) => void
}

/** One page of the pending staff rows as typed in the file (bound on the server): the row number, the person, and for the rows with an error each message. */
export function StaffImportRowsTable({ filter, showCode, rows, total, loading, state, onStateChange }: StaffImportRowsTableProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<StaffImportRow>[]>(() => [
    { id: 'rowNo', header: 'Row', accessorKey: 'rowNo' },
    ...(showCode ? [{ id: 'code', header: 'Staff Id', accessorFn: (row: StaffImportRow) => row.code ?? '-', enableSorting: false }] : []),
    { id: 'name', header: 'Name', accessorFn: (row) => joinFilled([row.lastName, row.firstName]) || '-', enableSorting: false },
    { id: 'gender', header: 'Gender', accessorFn: (row) => row.gender ?? '-', enableSorting: false },
    { id: 'dateOfBirth', header: 'Date Of Birth', accessorFn: (row) => row.dateOfBirth ?? '-', enableSorting: false },
    { id: 'mobile', header: 'Mobile Number', accessorFn: (row) => row.mobile ?? '-', enableSorting: false },
    { id: 'loginEmail', header: 'Sign-In Email', accessorFn: (row) => row.loginEmail ?? '-', enableSorting: false },
    { id: 'place', header: 'City And Country', accessorFn: (row) => joinFilled([row.city, row.state, row.country]) || '-', enableSorting: false },
    ...(filter === 'errors'
      ? [{
          id: 'errors', header: 'Errors', enableSorting: false, accessorFn: (row: StaffImportRow) => row.errors.join(' '),
          cell: ({ row }: { row: { original: StaffImportRow } }) => (
            <Stack gap={1}>
              {row.original.errors.map((message) => <Text key={message} tone="danger">{message}</Text>)}
            </Stack>
          ),
        }]
      : []),
  ], [filter, showCode])
  //#endregion

  //#region Render
  return (
    <DataTable level="secondary"
      id={filter === 'errors' ? 'tblStaffImportErrors' : 'tblStaffImportValid'}
      columns={columns}
      data={rows}
      getRowId={(row) => String(row.rowNo)}
      loading={loading}
      searchPlaceholder="Search by name or sign-in email"
      emptyTitle={filter === 'errors' ? 'No Rows With Errors' : 'No Rows To Import'}
      server={{ total, state, onStateChange }}
    />
  )
  //#endregion
}
