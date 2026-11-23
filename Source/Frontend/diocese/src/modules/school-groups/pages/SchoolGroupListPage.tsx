import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useDeleteSchoolGroup, useSchoolGroupList } from '../hooks/useSchoolGroups'
import type { SchoolGroup } from '../types/SchoolGroup.types'
import { SCHOOL_GROUP_PATHS, SCHOOL_GROUP_TITLE } from '../utils/schoolGroupUtils'

/**
 * The school groups of the diocese in the legacy school system (legacy `/school-group-list`; menu "Administration" > "School Group List",
 * feature 53). A group limits which schools its member logins see everywhere in the school system. Add, edit and delete need Read/Write,
 * which the Diocese API checks again (the legacy API checks no right at all).
 */
export default function SchoolGroupListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(SCHOOL_GROUP_PATHS.list)
  const { data, isLoading, isFetching, error } = useSchoolGroupList()
  const remove = useDeleteSchoolGroup()
  //#endregion

  //#region States
  const [toDelete, setToDelete] = useState<SchoolGroup | null>(null)
  //#endregion

  //#region Handlers
  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(SCHOOL_GROUP_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(SCHOOL_GROUP_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SchoolGroup>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'schoolCount', header: 'Number Of Schools', accessorKey: 'schoolCount', meta: { align: 'right' } },
    ...(access.canWrite
      ? [actionsColumn<SchoolGroup>((group) => [
          { key: 'edit', id: 'menuItemEditSchoolGroup', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(SCHOOL_GROUP_PATHS.edit, { state: { id: group.id } }) } },
          { key: 'delete', id: 'menuItemDeleteSchoolGroup', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(group) } },
        ])]
      : []),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={SCHOOL_GROUP_TITLE}
        actions={access.canWrite ? <Button id="btnAddSchoolGroup" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(SCHOOL_GROUP_PATHS.add) }}>Add School Group</Button> : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={SCHOOL_GROUP_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblSchoolGroups"
        columns={columns}
        data={data ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name..."
        exportFileName="school-groups"
        onRowClick={access.canWrite ? (row) => { void navigate(SCHOOL_GROUP_PATHS.edit, { state: { id: row.id } }) } : undefined}
        emptyTitle="No School Groups Found"
        emptyDescription={access.canWrite ? 'Add the first school group.' : 'The diocese has no school group.'}
      />
      <ConfirmDialog
        id="dlgDeleteSchoolGroup"
        open={toDelete !== null}
        title="Delete School Group"
        message={`Delete ${toDelete?.name ?? 'This School Group'}? Its Members Will See Every School Of The Diocese Again.`}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
