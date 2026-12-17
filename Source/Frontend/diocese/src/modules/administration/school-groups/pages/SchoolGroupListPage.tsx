import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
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
import { SCHOOL_GROUP_LIST_TITLE, SCHOOL_GROUP_PATHS } from '../utils/schoolGroupUtils'

/**
 * The school groups of the diocese in the legacy school system (legacy `/school-group-list`; menu "Administration" > "School Group List",
 * feature 53). A group limits which schools its member logins see everywhere in the school system. Add, edit and delete need Read/Write,
 * which the Diocese API checks again (the legacy API checks no right at all); a reader opens a group in view mode.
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
      onSuccess: (result) => { notify.result(SCHOOL_GROUP_LIST_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(SCHOOL_GROUP_LIST_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SchoolGroup>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'schoolCount', header: 'Number Of Schools', accessorKey: 'schoolCount', meta: { align: 'right' } },
    actionsColumn<SchoolGroup>((group) => access.canWrite
      ? [
          { key: 'edit', id: 'menuItemEditSchoolGroup', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(SCHOOL_GROUP_PATHS.edit, { state: { id: group.id } }) } },
          { key: 'delete', id: 'menuItemDeleteSchoolGroup', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(group) } },
        ]
      : [
          { key: 'view', id: 'menuItemViewSchoolGroup', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(SCHOOL_GROUP_PATHS.edit, { state: { id: group.id } }) } },
        ]),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={SCHOOL_GROUP_LIST_TITLE}
        actions={access.canWrite ? <Button id="btnAddSchoolGroup" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(SCHOOL_GROUP_PATHS.add) }}>Add School Group</Button> : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={SCHOOL_GROUP_LIST_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblSchoolGroups"
        columns={columns}
        data={data ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="school-groups"
        onRowClick={(row) => { void navigate(SCHOOL_GROUP_PATHS.edit, { state: { id: row.id } }) }}
        emptyTitle="No School Groups Found"
        emptyDescription={access.canWrite ? 'Add the first school group.' : 'The diocese has no school group.'}
      />
      <ConfirmDialog
        id="dlgDeleteSchoolGroup"
        open={toDelete !== null}
        title="Delete School Group"
        message="Are you sure to delete this School Group? Its members will see every school of the diocese again."
        recordName={toDelete?.name}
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
