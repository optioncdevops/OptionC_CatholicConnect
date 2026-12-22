import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { Fact, Grid, Stack } from '@app/components/layout'
import { Badge, Modal } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import type { ClergyHistoryEntry, ClergyRecord } from '../../types/ClergyAssignment.types'
import { RECORD_TYPE_LABELS, STATUS_TONES } from '../../utils/clergyAssignmentUtils'

export interface ClergyRecordModalProps {
  /** The record to show; null keeps the dialog closed. */
  record: ClergyRecord | null
  onClose: () => void
}

/** The assignment history of one priest: his home diocese or order, his present assignments, and every post he has held with its dates and status. */
export function ClergyRecordModal({ record, onClose }: ClergyRecordModalProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<ClergyHistoryEntry>[]>(() => [
    { id: 'type', header: 'Type', accessorFn: (entry) => RECORD_TYPE_LABELS[entry.type] },
    { id: 'place', header: 'Place', accessorKey: 'place' },
    { id: 'role', header: 'Role', accessorKey: 'role' },
    { id: 'start', header: 'From', accessorFn: (entry) => formatDate(entry.start), sortingFn: (a, b) => a.original.start.localeCompare(b.original.start) },
    { id: 'end', header: 'To', accessorFn: (entry) => (entry.end ? formatDate(entry.end) : 'Present') },
    { id: 'status', header: 'Status', accessorKey: 'status', cell: ({ row }) => <Badge tone={STATUS_TONES[row.original.status]}>{row.original.status}</Badge> },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal id="dlgRecord" open={record !== null} onClose={onClose} title={record?.name ?? ''} description="Assignment history" size="xl">
      {record && (
        <Stack gap={4}>
          <Grid cols={2}>
            <Fact id="txtRecordHome" label="Home Diocese Or Order" value={record.home} />
            <Fact id="txtRecordCurrent" label="Current Assignment" value={record.current} />
          </Grid>
          <DataTable id="tblHistory" level="secondary" searchable={false} columns={columns} data={record.history} getRowId={(entry) => entry.key} emptyTitle="No Assignments Yet" />
        </Stack>
      )}
    </Modal>
  )
  //#endregion
}
