import { useMemo, useState } from 'react'
import { ArrowLeft, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteDirectoryContact, useDirectoryContacts } from '../hooks/useCommunityDirectory'
import type { DirectoryContactRow } from '../types/CommunityDirectory.types'
import { ADD_DIRECTORY_CONTACT_PATH, COMMUNITY_DIRECTORY_PAGE_TITLE, COMMUNITY_DIRECTORY_PATH, DIRECTORY_CONTACTS_PAGE_TITLE, EDIT_DIRECTORY_CONTACT_PATH } from '../utils/communityDirectoryUtils'

/**
 * Who To Contact For (`/directory-contacts`, opened from the Parish tab of the Community Directory): the parish's topics and who to contact for each
 * (script 868), at most 50 rows, so the grid is bound on the client. A Read/Write role on the directory adds, edits and deletes; a Read Only role sees the
 * list only (the API checks the right again).
 */
export default function DirectoryContactListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(COMMUNITY_DIRECTORY_PATH)
  const contacts = useDirectoryContacts()
  const remove = useDeleteDirectoryContact()
  //#endregion

  //#region States
  const [toDelete, setToDelete] = useState<DirectoryContactRow | null>(null)
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(DIRECTORY_CONTACTS_PAGE_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(DIRECTORY_CONTACTS_PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DirectoryContactRow>[]>(() => [
    ...(access.canWrite
      ? [actionsColumn<DirectoryContactRow>((row) => [
          { key: 'edit', id: 'menuItemEditDirectoryContact', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(EDIT_DIRECTORY_CONTACT_PATH, { state: { id: row.id } }) } },
          { key: 'delete', id: 'menuItemDeleteDirectoryContact', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ])]
      : []),
    { id: 'sortOrder', header: 'Order', accessorFn: (row) => intToText(row.sortOrder) },
    { id: 'topic', header: 'Topic', accessorKey: 'topic' },
    { id: 'contactName', header: 'Contact', accessorKey: 'contactName' },
    { id: 'phone', header: 'Phone', accessorFn: (row) => row.phone ?? '-' },
    { id: 'email', header: 'Email', accessorFn: (row) => row.email ?? '-' },
    { id: 'messageUserName', header: 'Message To', accessorFn: (row) => row.messageUserName ?? '-' },
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={DIRECTORY_CONTACTS_PAGE_TITLE}
        breadcrumbs={[{ label: COMMUNITY_DIRECTORY_PAGE_TITLE, to: COMMUNITY_DIRECTORY_PATH }, { label: DIRECTORY_CONTACTS_PAGE_TITLE }]}
        actions={
          <Row gap={2}>
            <Button id="btnBackToDirectory" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(COMMUNITY_DIRECTORY_PATH) }}>{COMMUNITY_DIRECTORY_PAGE_TITLE}</Button>
            <Show when={access.canWrite}>
              <Button id="btnAddDirectoryContact" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(ADD_DIRECTORY_CONTACT_PATH) }}>Add Topic</Button>
            </Show>
          </Row>
        }
      />
      <Show when={contacts.error}>
        <Alert tone="danger" title={DIRECTORY_CONTACTS_PAGE_TITLE}>{errorMessage(contacts.error)}</Alert>
      </Show>
      <DataTable
        id="tblDirectoryContacts"
        columns={columns}
        data={contacts.data ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={access.canWrite ? (row) => { void navigate(EDIT_DIRECTORY_CONTACT_PATH, { state: { id: row.id } }) } : undefined}
        loading={contacts.isLoading || contacts.isFetching}
        emptyTitle="No Topics Found"
        emptyDescription={access.canWrite ? 'Add the first topic, for example "Baptism, weddings, funerals".' : 'The parish has not listed any topics yet.'}
      />
      <ConfirmDialog
        id="dlgDeleteDirectoryContact"
        open={toDelete !== null}
        title="Delete Topic"
        message="Are you sure you want to delete this topic? This cannot be undone."
        recordName={toDelete?.topic}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
