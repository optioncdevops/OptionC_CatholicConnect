import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { Flag, Pencil, RotateCcw } from '@app/components/icons/fontAwesome'
import { Badge, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { toPascalCase } from '@app/utilities/valueConvert'
import type { AssignmentFilter, PostAssignment, PostTabKey } from '../../types/ClergyAssignment.types'
import { ASSIGNMENT_FILTER_OPTIONS, POST_TAB_CONFIG, STATUS_TONES, matchesAssignmentFilter } from '../../utils/clergyAssignmentUtils'

export interface PostAssignmentsTabProps {
  type: PostTabKey
  rows: PostAssignment[]
  onEdit: (item: PostAssignment) => void
  onEnd: (item: PostAssignment) => void
}

/** The Institutions, Outside For Study, Outside Clergy and Diocese Office tabs: the assignments with a status, the Show filter, and Edit and End for each open one. */
export function PostAssignmentsTab({ type, rows, onEdit, onEnd }: PostAssignmentsTabProps) {
  //#region States
  const [filter, setFilter] = useState<AssignmentFilter>('open')
  //#endregion

  //#region Functions
  const config = POST_TAB_CONFIG[type]
  const shown = useMemo(() => rows.filter((item) => matchesAssignmentFilter(item, filter)), [rows, filter])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<PostAssignment>[]>(() => [
    actionsColumn<PostAssignment>((item) => item.end !== null ? [] : [
      { key: 'edit', id: 'btnEditAssignment', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { onEdit(item) } },
      { key: 'end', id: 'btnEndAssignment', label: config.endLabel, icon: <Icon as={type === 'study' ? RotateCcw : Flag} />, onSelect: () => { onEnd(item) } },
    ], (item) => item.name),
    { id: 'name', header: 'Name', accessorKey: 'name' },
    ...(type === 'outside' ? [{ id: 'home', header: 'Home Diocese Or Order', accessorKey: 'home' } satisfies ColumnDef<PostAssignment>] : []),
    { id: 'place', header: config.place, accessorKey: 'place' },
    { id: 'role', header: config.role, accessorKey: 'role' },
    ...(type === 'study' ? [{ id: 'country', header: 'Country', accessorFn: (item) => item.country || '-' } satisfies ColumnDef<PostAssignment>] : []),
    { id: 'start', header: 'Start Date', accessorFn: (item) => formatDate(item.start), sortingFn: (a, b) => a.original.start.localeCompare(b.original.start) },
    { id: 'until', header: config.until, accessorFn: (item) => formatDate(item.expectedEnd), sortingFn: (a, b) => (a.original.expectedEnd ?? '').localeCompare(b.original.expectedEnd ?? '') },
    ...(type === 'outside' ? [{ id: 'standing', header: 'Good Standing Letter', accessorFn: (item) => formatDate(item.goodStandingOn) } satisfies ColumnDef<PostAssignment>] : []),
    ...(type === 'institution' || type === 'office' ? [{ id: 'post', header: 'Parish Post', accessorKey: 'postText' } satisfies ColumnDef<PostAssignment>] : []),
    { id: 'status', header: 'Status', accessorKey: 'status', cell: ({ row }) => <Badge tone={STATUS_TONES[row.original.status]}>{row.original.status}</Badge> },
  ], [config, type, onEdit, onEnd])
  //#endregion

  //#region Render
  return (
    <DataTable
      id={`tblClergy${toPascalCase(type)}`}
      columns={columns}
      data={shown}
      getRowId={(item) => String(item.id)}
      initiallyHidden={['standing']}
      exportFileName={`${type}-assignments`}
      emptyTitle="No Assignments Found"
      emptyDescription={`Use ${config.add} to add one.`}
      filters={(
        <Select
          id="ddlAssignmentShow"
          label="Show"
          clearable={false}
          searchable={false}
          options={ASSIGNMENT_FILTER_OPTIONS}
          value={filter}
          onChange={(next) => { setFilter(next === 'ended' || next === 'all' ? next : 'open') }}
        />
      )}
    />
  )
  //#endregion
}
