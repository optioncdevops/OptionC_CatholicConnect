import { useMemo, useState } from 'react'
import { Save, Undo2 } from 'lucide-react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage, type PageQuery } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Switch } from '@app/components/form'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { idToText } from '@app/utilities/valueConvert'
import { useOrganizationAccessRights, useSaveOrganizationAccessRights } from '../hooks/useOrganizations'
import type { OrganizationAccessRight, OrganizationAccessSwitches } from '../types/Organization.types'
import { ORGANIZATION_PATHS, toAccessItems } from '../utils/organizationUtils'

const PAGE_TITLE = 'Organization Access Rights'

/**
 * Organization Access Rights (`/organization-access-rights`, SuperAdmin; legacy `GetEcoSystemAccessRights` ActionId 1): the organisations whose
 * licence has not ended, paged on the server, with a DMS Access and an Event Access switch per row. Changed rows are kept on the page across pages and sent
 * together with Save (at most 100 rows, the API limit); an ended organisation is changed through its Edit form.
 */
export default function OrganizationAccessRightsPage() {
  //#region Hooks
  const access = useFeatureAccess(ORGANIZATION_PATHS.accessRights)
  const save = useSaveOrganizationAccessRights()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [changes, setChanges] = useState<Record<number, OrganizationAccessSwitches>>({})
  const query: PageQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
  }
  const { data, isLoading, isFetching, error } = useOrganizationAccessRights(query)
  const changedCount = Object.keys(changes).length
  //#endregion

  //#region Handlers
  const handleToggle = (row: OrganizationAccessRight, change: Partial<OrganizationAccessSwitches>) => {
    setChanges((current) => {
      const next = { ...current }
      const merged = { isDmsAccess: current[row.organizationId]?.isDmsAccess ?? row.isDmsAccess, isEventAccess: current[row.organizationId]?.isEventAccess ?? row.isEventAccess, ...change }
      if (merged.isDmsAccess === row.isDmsAccess && merged.isEventAccess === row.isEventAccess) delete next[row.organizationId]
      else next[row.organizationId] = merged
      return next
    })
  }

  const handleReset = () => { setChanges({}) }

  const handleSave = () => {
    save.mutate({ items: toAccessItems(changes) }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setChanges({}) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<OrganizationAccessRight>[]>(() => [
    { id: 'id', header: 'Org ID', accessorKey: 'organizationId' },
    { id: 'name', header: 'Organization Name', accessorKey: 'organizationName' },
    { id: 'startDate', header: 'Start Date', accessorFn: (row) => formatDate(row.dmsStartDate), enableSorting: false },
    { id: 'endDate', header: 'End Date', accessorFn: (row) => formatDate(row.dmsEndDate) },
    {
      id: 'dmsAccess',
      header: 'DMS Access',
      enableSorting: false,
      accessorFn: (row) => ((changes[row.organizationId]?.isDmsAccess ?? row.isDmsAccess) ? 'Yes' : 'No'),
      cell: ({ row }) => (
        <Switch
          id={`chkDmsAccess${idToText(row.original.organizationId)}`}
          label="DMS Access"
          checked={changes[row.original.organizationId]?.isDmsAccess ?? row.original.isDmsAccess}
          disabled={!access.canWrite}
          onChange={(checked) => { handleToggle(row.original, { isDmsAccess: checked }) }}
        />
      ),
    },
    {
      id: 'eventAccess',
      header: 'Event Access',
      enableSorting: false,
      accessorFn: (row) => ((changes[row.organizationId]?.isEventAccess ?? row.isEventAccess) ? 'Yes' : 'No'),
      cell: ({ row }) => (
        <Switch
          id={`chkEventAccess${idToText(row.original.organizationId)}`}
          label="Event Access"
          checked={changes[row.original.organizationId]?.isEventAccess ?? row.original.isEventAccess}
          disabled={!access.canWrite}
          onChange={(checked) => { handleToggle(row.original, { isEventAccess: checked }) }}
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
              <Button id="btnSaveAccessRights" startIcon={<Icon as={Save} />} disabled={changedCount === 0} loading={save.isPending} onClick={handleSave}>Save</Button>
              <Button id="btnResetAccessRights" variant="outline" startIcon={<Icon as={Undo2} />} disabled={changedCount === 0 || save.isPending} onClick={handleReset}>Reset</Button>
            </Row>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblOrganizationAccessRights"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => idToText(row.organizationId)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by organization name or id..."
        emptyTitle="No Organizations Found"
        emptyDescription="Only organizations whose licence has not ended are listed."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
