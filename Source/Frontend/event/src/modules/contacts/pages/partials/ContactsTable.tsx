import { useMemo, useState } from 'react'
import { Eye, Pencil, Star, StarOff, Trash2 } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show } from '@app/components/layout'
import { Alert, Badge, ConfirmDialog, Icon, type MenuItemDef } from '@app/components/ui'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useContactList, useDeleteContact, useSetContactFavourite } from '../../hooks/useContacts'
import type { Contact, ContactFormState } from '../../types/Contact.types'
import { contactName, toContactQuery } from '../../utils/contactUtils'
import { ContactEventSelect } from './ContactEventSelect'

export interface ContactsTableProps {
  /** False for a Read Only role: the rows only open as View and there is no favourite toggle or Delete. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The Contacts tab: the contacts of the parish, paged, searched (start of the first name, last name, company or e-mail) and sorted (favourites first,
 * then Name, Company or Email) on the server. The row menu opens the form (Edit or View), toggles the favourite flag and deletes after a confirmation.
 */
export function ContactsTable({ canChange, pageTitle }: ContactsTableProps) {
  //#region Hooks
  const navigate = useNavigate()
  const remove = useDeleteContact()
  const { mutate: setFavourite, isPending: isTogglingFavourite } = useSetContactFavourite()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<Contact | null>(null)
  const [eventFilter, setEventFilter] = useState('')
  const { data, isLoading, isFetching, error } = useContactList(toContactQuery(state, toPositiveInt(eventFilter)))
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  const chooseEvent = (value: string) => {
    setEventFilter(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  //#region Columns
  const columns = useMemo<ColumnDef<Contact>[]>(() => [
    { id: 'name', header: 'Name', accessorFn: (row) => contactName(row) },
    {
      id: 'isFavourite',
      header: 'Favourite',
      accessorFn: (row) => (row.isFavourite ? 'Favourite' : ''),
      enableSorting: false,
      cell: ({ row }) => (row.original.isFavourite ? <Badge tone="gold" dot>Favourite</Badge> : null),
    },
    { id: 'eventName', header: 'Event', accessorFn: (row) => row.eventName || '-', enableSorting: false },
    { id: 'categoryName', header: 'Category', accessorKey: 'categoryName', enableSorting: false },
    { id: 'company', header: 'Company', accessorKey: 'company' },
    { id: 'jobTitle', header: 'Job Title', accessorKey: 'jobTitle', enableSorting: false },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'phone', header: 'Phone', accessorKey: 'phone', enableSorting: false },
    actionsColumn<Contact>((row) => {
      const formState: ContactFormState = { id: row.id }
      if (!canChange) return [{ key: 'view', id: 'menuItemViewContact', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/edit-contact', { state: formState }) } }]
      const toggle = () => {
        setFavourite({ id: row.id, isFavourite: !row.isFavourite }, {
          onSuccess: (result) => { notify.result(pageTitle, result) },
          onError: (e) => { notify.failure(pageTitle, e) },
        })
      }
      const items: MenuItemDef[] = [
        { key: 'edit', id: 'menuItemEditContact', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-contact', { state: formState }) } },
        row.isFavourite
          ? { key: 'unfavourite', id: 'menuItemUnfavouriteContact', label: 'Remove From Favourites', icon: <Icon as={StarOff} />, onSelect: toggle }
          : { key: 'favourite', id: 'menuItemFavouriteContact', label: 'Add To Favourites', icon: <Icon as={Star} />, onSelect: toggle },
        { key: 'delete', id: 'menuItemDeleteContact', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(row) } },
      ]
      return items
    }),
  ], [canChange, navigate, setFavourite, pageTitle])
  //#endregion

  //#region Render
  return (
    <>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <ContactEventSelect value={eventFilter} onChange={chooseEvent} />
      <DataTable
        id="tblContacts"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching || isTogglingFavourite}
        searchPlaceholder="Search By Name, Company Or Email"
        exportFileName="contacts"
        emptyTitle="No Contacts Found"
        emptyDescription={canChange ? 'Try a different search, or add the first contact.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteContact"
        open={toDelete !== null}
        title="Delete Contact"
        message={toDelete ? `The Contact ${contactName(toDelete)} Will Be Deleted. This Cannot Be Undone.` : ''}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </>
  )
  //#endregion
}
