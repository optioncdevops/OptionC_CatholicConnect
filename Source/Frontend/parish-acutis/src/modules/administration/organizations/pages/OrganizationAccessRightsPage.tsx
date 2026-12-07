import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { CommonSwitch, Form, FormActions } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { idToText } from '@app/utilities/valueConvert'
import { useOrganizationAccessRights, useSaveOrganizationAccessRights } from '../hooks/useOrganizations'
import type { OrganizationAccessRight, OrganizationAccessSwitches, OrganizationListQuery } from '../types/Organization.types'
import { ORGANIZATION_PATHS, accessLabel, toAccessItems } from '../utils/organizationUtils'

const PAGE_TITLE = 'Organization Rights'

/**
 * Organization Rights (`/organization-access-rights`, menu feature 15), as Donor's SuperAdmin page: the organisations whose licence has not ended, paged on
 * the server, with a DMS Access and an Event Access switch per row (only the toggle: the column header names it, owner request). Changed rows are kept across pages and sent together with Save (at most 100 rows, the API limit);
 * Cancel discards them, and leaving the page with unsaved changes asks first (the shared `Form`), as the User Rights page does. An ended organisation is changed
 * through its Edit form.
 */
export default function OrganizationAccessRightsPage() {
  //#region Hooks
  const access = useFeatureAccess(ORGANIZATION_PATHS.accessRights)
  const save = useSaveOrganizationAccessRights()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [changes, setChanges] = useState<Record<number, OrganizationAccessSwitches>>({})
  //#endregion

  //#region Functions
  const query: OrganizationListQuery = {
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

  const handleCancel = () => { setChanges({}) }

  const handleSave = () => {
    save.mutate(toAccessItems(changes), {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setChanges({})
      },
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
      meta: { align: 'center' },
      accessorFn: (row) => accessLabel(changes[row.organizationId]?.isDmsAccess ?? row.isDmsAccess),
      cell: ({ row }) => (
        <Row justify="center">
          <CommonSwitch
            name={`chkDmsAccess${idToText(row.original.organizationId)}`}
            label=""
            checked={changes[row.original.organizationId]?.isDmsAccess ?? row.original.isDmsAccess}
            disabled={!access.canWrite}
            onCheckedChange={(checked) => { handleToggle(row.original, { isDmsAccess: checked }) }}
          />
        </Row>
      ),
    },
    {
      id: 'eventAccess',
      header: 'Event Access',
      enableSorting: false,
      meta: { align: 'center' },
      accessorFn: (row) => accessLabel(changes[row.organizationId]?.isEventAccess ?? row.isEventAccess),
      cell: ({ row }) => (
        <Row justify="center">
          <CommonSwitch
            name={`chkEventAccess${idToText(row.original.organizationId)}`}
            label=""
            checked={changes[row.original.organizationId]?.isEventAccess ?? row.original.isEventAccess}
            disabled={!access.canWrite}
            onCheckedChange={(checked) => { handleToggle(row.original, { isEventAccess: checked }) }}
          />
        </Row>
      ),
    },
  ], [changes, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Form id="formOrganizationAccessRights" readOnly={!access.canWrite} dirty={changedCount > 0} submitting={save.isPending} onSubmit={(e) => { e.preventDefault(); handleSave() }}>
        <DataTable
          id="tblOrganizationAccessRights"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => idToText(row.organizationId)}
          loading={isLoading || isFetching}
          emptyTitle="No Organizations Found"
          emptyDescription="Only organizations whose licence has not ended are listed."
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
          footer={(
            <FormActions variant="footer">
              <Show when={access.canWrite}>
                <Button startIcon={<Icon as={Save} />} id="btnSaveAccessRights" type="submit" variant="primary" loading={save.isPending} disabled={changedCount === 0}>Save</Button>
              </Show>
              <Button startIcon={<Icon as={X} />} id="btnCancelAccessRights" variant="outline" onClick={handleCancel} disabled={changedCount === 0 || save.isPending}>Cancel</Button>
            </FormActions>
          )}
        />
      </Form>
    </Stack>
  )
  //#endregion
}
