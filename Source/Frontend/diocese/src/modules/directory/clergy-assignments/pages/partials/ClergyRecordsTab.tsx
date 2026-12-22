import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { Eye } from '@app/components/icons/fontAwesome'
import { Row } from '@app/components/layout'
import { Badge, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import type { ClergyRecord, RecordTypeKey } from '../../types/ClergyAssignment.types'
import { RECORD_TYPE_LABELS, RECORD_TYPE_OPTIONS, matchesRecordType } from '../../utils/clergyAssignmentUtils'
import { ClergyRecordModal } from './ClergyRecordModal'

export interface ClergyRecordsTabProps {
  rows: ClergyRecord[]
}

/** The Clergy Records tab: every priest with the kinds of assignment he holds now, filtered by assignment type, and his full history in a dialog (View Record). */
export function ClergyRecordsTab({ rows }: ClergyRecordsTabProps) {
  //#region States
  const [type, setType] = useState('')
  const [viewing, setViewing] = useState<ClergyRecord | null>(null)
  //#endregion

  //#region Functions
  const shown = useMemo(() => rows.filter((record) => matchesRecordType(record, type)), [rows, type])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ClergyRecord>[]>(() => [
    actionsColumn<ClergyRecord>((record) => [
      { key: 'view', id: 'btnViewRecord', label: 'View Record', icon: <Icon as={Eye} />, onSelect: () => { setViewing(record) } },
    ], (record) => record.name),
    { id: 'name', header: 'Name', accessorKey: 'name' },
    {
      id: 'types',
      header: 'Assignment Type',
      accessorFn: (record) => record.types.map((item: RecordTypeKey) => RECORD_TYPE_LABELS[item]).join(', ') || 'Not Assigned',
      cell: ({ row }) => (
        <Row gap={1} wrap>
          {row.original.types.length > 0
            ? row.original.types.map((item) => <Badge key={item} tone="primary">{RECORD_TYPE_LABELS[item]}</Badge>)
            : <Badge tone="warning">Not Assigned</Badge>}
        </Row>
      ),
    },
    { id: 'current', header: 'Current Assignment', accessorKey: 'current' },
    { id: 'since', header: 'Since', accessorFn: (record) => formatDate(record.since), sortingFn: (a, b) => (a.original.since ?? '').localeCompare(b.original.since ?? '') },
    { id: 'home', header: 'Home Diocese Or Order', accessorKey: 'home' },
  ], [])
  //#endregion

  //#region Render
  return (
    <>
      <DataTable
        id="tblRecords"
        columns={columns}
        data={shown}
        getRowId={(record) => record.id}
        exportFileName="clergy-records"
        emptyTitle="No Clergy Found"
        filters={(
          <Select id="ddlRecordType" label="Assignment Type" placeholder="All types" options={RECORD_TYPE_OPTIONS} value={type} onChange={(next) => { setType(next ?? '') }} />
        )}
      />
      <ClergyRecordModal record={viewing} onClose={() => { setViewing(null) }} />
    </>
  )
  //#endregion
}
