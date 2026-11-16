import { useMemo, useState } from 'react'
import { Star, StarOff } from 'lucide-react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { useParishUserList, useSetUserFavourite } from '../../hooks/useContacts'
import type { ParishUser } from '../../types/Contact.types'
import { toContactQuery } from '../../utils/contactUtils'

export interface ParishUsersTableProps {
  /** False for a Read Only role: there is no favourite toggle. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The Parish Users tab: the active users of the parish, read only (they are edited under Users), paged, searched (start of the first name, last name
 * or e-mail) and sorted (favourites first, then Name or Email) on the server. The only action is the favourite flag, kept per parish.
 */
export function ParishUsersTable({ canChange, pageTitle }: ParishUsersTableProps) {
  //#region Hooks
  const { mutate: setFavourite, isPending: isTogglingFavourite } = useSetUserFavourite()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useParishUserList(toContactQuery(state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ParishUser>[]>(() => {
    const base: ColumnDef<ParishUser>[] = [
      { id: 'name', header: 'Name', accessorKey: 'name' },
      {
        id: 'isFavourite',
        header: 'Favourite',
        accessorFn: (row) => (row.isFavourite ? 'Favourite' : ''),
        enableSorting: false,
        cell: ({ row }) => (row.original.isFavourite ? <Badge tone="gold" dot>Favourite</Badge> : null),
      },
      { id: 'email', header: 'Email', accessorKey: 'email' },
      { id: 'roleName', header: 'Role', accessorFn: (row) => row.roleName ?? '', enableSorting: false },
    ]
    if (canChange) {
      base.push(actionsColumn<ParishUser>((row) => {
        const toggle = () => {
          setFavourite({ userId: row.userId, isFavourite: !row.isFavourite }, {
            onSuccess: (result) => { notify.result(pageTitle, result) },
            onError: (e) => { notify.failure(pageTitle, e) },
          })
        }
        return [
          row.isFavourite
            ? { key: 'unfavourite', id: 'menuItemUnfavouriteUser', label: 'Remove From Favourites', icon: <Icon as={StarOff} />, onSelect: toggle }
            : { key: 'favourite', id: 'menuItemFavouriteUser', label: 'Add To Favourites', icon: <Icon as={Star} />, onSelect: toggle },
        ]
      }))
    }
    return base
  }, [canChange, setFavourite, pageTitle])
  //#endregion

  //#region Render
  return (
    <>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblParishUsers"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.userId)}
        loading={isLoading || isFetching || isTogglingFavourite}
        searchPlaceholder="Search By Name Or Email"
        exportFileName="parish-users"
        emptyTitle="No Users Found"
        emptyDescription="Try a different search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </>
  )
  //#endregion
}
