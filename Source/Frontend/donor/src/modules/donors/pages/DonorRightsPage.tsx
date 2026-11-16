import { useMemo, useState } from 'react'
import { Save, Undo2 } from 'lucide-react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Switch } from '@app/components/form'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { idToText } from '@app/utilities/valueConvert'
import { useDonorRights, useSaveDonorRights } from '../hooks/useDonors'
import type { DonorRight } from '../types/Donor.types'
import { DONOR_PATHS, toPageQuery, toRightItems } from '../utils/donorUtils'

const PAGE_TITLE = 'Donor Rights'

/**
 * Donor Rights (`/donor-rights`, Admin; legacy `GetDonorsListforRights` / `DonorAccessRights`, now with a menu entry): the donors of the
 * organisation who have signed in once, paged on the server (sort keys `name`, `email`), with a DMS Access switch per row. Changed rows are kept
 * across pages and sent together with Save (at most 100 rows, the API limit). A donor switched off leaves the donor list until switched on again.
 */
export default function DonorRightsPage() {
  //#region Hooks
  const access = useFeatureAccess(DONOR_PATHS.rights)
  const save = useSaveDonorRights()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [changes, setChanges] = useState<Record<number, boolean>>({})
  const { data, isLoading, isFetching, error } = useDonorRights(toPageQuery(state))
  const changedCount = Object.keys(changes).length
  //#endregion

  //#region Handlers
  const handleToggle = (row: DonorRight, checked: boolean) => {
    setChanges((current) => {
      const next = { ...current }
      if (checked === row.isDmsAccess) delete next[row.userId]
      else next[row.userId] = checked
      return next
    })
  }

  const handleReset = () => { setChanges({}) }

  const handleSave = () => {
    save.mutate({ items: toRightItems(changes) }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setChanges({}) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DonorRight>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    {
      id: 'dmsAccess',
      header: 'DMS Access',
      enableSorting: false,
      accessorFn: (row) => ((changes[row.userId] ?? row.isDmsAccess) ? 'Yes' : 'No'),
      cell: ({ row }) => (
        <Switch
          id={`chkDmsAccess${idToText(row.original.userId)}`}
          label="DMS Access"
          checked={changes[row.original.userId] ?? row.original.isDmsAccess}
          disabled={!access.canWrite}
          onChange={(checked) => { handleToggle(row.original, checked) }}
        />
      ),
    },
  ], [changes, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Row gap={2}>
              <Button id="btnResetDonorRights" variant="outline" startIcon={<Icon as={Undo2} />} disabled={changedCount === 0 || save.isPending} onClick={handleReset}>Reset</Button>
              <Button id="btnSaveDonorRights" startIcon={<Icon as={Save} />} disabled={changedCount === 0} loading={save.isPending} onClick={handleSave}>Save</Button>
            </Row>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblDonorRights"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => idToText(row.userId)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name or email..."
        emptyTitle="No Donors Found"
        emptyDescription="Donors are listed here after they have signed in once."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
