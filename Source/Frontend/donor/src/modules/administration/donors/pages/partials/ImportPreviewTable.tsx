import { useMemo } from 'react'
import { Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Text } from '@app/components/layout'
import { Badge, Icon } from '@app/components/ui'
import { formatPhoneMask } from '@app/utilities/phoneFormat'
import { idToText } from '@app/utilities/valueConvert'
import type { DonorImportPreviewRow } from '../../types/Donor.types'
import { donorName, importErrorText, importStatusTone } from '../../utils/donorUtils'
import { DONOR_IMPORT_LIMITS } from '../../validators/Donor.validator'

interface ImportPreviewTableProps {
  rows: DonorImportPreviewRow[]
  onEdit: (row: DonorImportPreviewRow) => void
  onRemove: (row: DonorImportPreviewRow) => void
}

/**
 * The preview of the import: one line per worksheet row (empty rows skipped by the server), the status of its e-mail (New, Existing, Deleted
 * restored, Member skipped) and its errors. A bounded list (at most 2,000 rows read from one file), so the table pages and searches in the
 * browser. Edit opens the row in a dialog; Remove leaves it out of the import.
 */
export function ImportPreviewTable({ rows, onEdit, onRemove }: ImportPreviewTableProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<DonorImportPreviewRow>[]>(() => [
    { id: 'row', header: 'Row', accessorKey: 'rowNumber' },
    { id: 'name', header: 'Name', accessorFn: (row) => donorName(row) },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'gender', header: 'Gender', accessorKey: 'gender' },
    { id: 'dateOfBirth', header: 'Date Of Birth', accessorKey: 'dateOfBirth' },
    { id: 'phone', header: 'Phone Number', accessorFn: (row) => formatPhoneMask(row.phoneNumber) || row.phoneNumber, meta: { nowrap: true } },
    { id: 'state', header: 'State', accessorKey: 'physicalState' },
    { id: 'country', header: 'Country', accessorKey: 'physicalCountry' },
    {
      id: 'status',
      header: 'Email Status',
      accessorKey: 'emailStatus',
      cell: ({ row }) => (row.original.emailStatus ? <Badge tone={importStatusTone(row.original.emailStatus)}>{row.original.emailStatus}</Badge> : '-'),
    },
    {
      id: 'errors',
      header: 'Errors',
      accessorFn: (row) => importErrorText(row),
      cell: ({ row }) => (row.original.errors.length > 0 ? <Text tone="danger">{importErrorText(row.original)}</Text> : <Badge tone="success">Valid</Badge>),
    },
    actionsColumn<DonorImportPreviewRow>((row) => [
      { key: 'edit', id: 'menuItemEditImportRow', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { onEdit(row) } },
      { key: 'remove', id: 'menuItemRemoveImportRow', label: 'Remove', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { onRemove(row) } },
    ]),
  ], [onEdit, onRemove])
  //#endregion

  //#region Render
  return (
    <DataTable
      id="tblImportPreview"
      columns={columns}
      data={rows}
      getRowId={(row) => idToText(row.rowNumber)}
      onRowClick={onEdit}
      initialPageSize={25}
      emptyTitle="No Rows To Import"
      emptyDescription={`Upload a workbook with up to ${String(DONOR_IMPORT_LIMITS.maxRows)} donors.`}
    />
  )
  //#endregion
}
