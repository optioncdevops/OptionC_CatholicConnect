import { useMemo, useState } from 'react'
import { ArrowLeft, Save, X } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { CommonSwitch, Form, FormActions } from '@app/components/formControls'
import { Fact, Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { idToText } from '@app/utilities/valueConvert'
import { useAICustomer, useAICustomerUsers, useAllowedUserIds, useSaveAICustomerUsers } from '../hooks/useAICustomers'
import type { AICustomerUser, AICustomerUserQuery } from '../types/AICustomer.types'
import { AI_CUSTOMER_PATHS, aiCustomerIdFromState, aiCustomerTenantTypeLabel, applyUserChanges } from '../utils/aiCustomerUtils'
import { validateAllowedUserCount } from '../validators/AICustomer.validator'

const PAGE_TITLE = 'AI Customer Users'

/**
 * The users of one AI customer (`/ai-customer-users`, the id in `location.state`): the candidate users in the customer's scope, paged, sorted and searched on the server (`FullName`, `Email`,
 * `RoleName` are the sort keys the API whitelists), each with a switch for "allowed". The switches are kept across pages and Save replaces the allowed set with the server's set plus the changes
 * (at most 5,000 users); Cancel discards them, and leaving the page with unsaved changes asks first (the shared `Form`). "Allow All Users" is shown read-only: it is changed on the customer's form.
 */
export default function AICustomerUsersPage() {
  //#region Hooks
  const navigate = useNavigate()
  const id = aiCustomerIdFromState(useLocation().state)
  const access = useFeatureAccess(AI_CUSTOMER_PATHS.list)
  const customer = useAICustomer(id)
  const allowed = useAllowedUserIds(id ?? 0)
  const save = useSaveAICustomerUsers()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [changes, setChanges] = useState<ReadonlyMap<number, boolean>>(new Map())
  //#endregion

  //#region Functions
  const query: AICustomerUserQuery = {
    accountId: id ?? 0,
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
  }
  const { data, isLoading, isFetching, error } = useAICustomerUsers(query)
  const account = customer.data?.account
  //#endregion

  //#region Handlers
  /** Records a switch: a user put back to what the server holds is no longer a change. */
  const handleToggle = (user: AICustomerUser, checked: boolean) => {
    setChanges((current) => {
      const next = new Map(current)
      if (checked === user.isAllowed) next.delete(user.userId)
      else next.set(user.userId, checked)
      return next
    })
  }

  const handleCancel = () => { setChanges(new Map()) }

  const handleSave = () => {
    if (id === undefined || allowed.data === undefined) return
    const userIds = applyUserChanges(allowed.data, changes)
    const problem = validateAllowedUserCount(userIds.length)
    if (problem) {
      notify.error(PAGE_TITLE, problem)
      return
    }
    save.mutate({ accountId: id, userIds }, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setChanges(new Map())
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AICustomerUser>[]>(() => [
    { id: 'FullName', header: 'Name', accessorKey: 'fullName' },
    { id: 'Email', header: 'Email', accessorKey: 'email' },
    { id: 'RoleName', header: 'Role', accessorFn: (user) => user.roleName ?? '' },
    { id: 'parishName', header: 'Parish', accessorFn: (user) => user.parishName ?? '', enableSorting: false },
    {
      id: 'isAllowed',
      header: 'Allowed',
      enableSorting: false,
      meta: { align: 'center' },
      accessorFn: (user) => ((changes.get(user.userId) ?? user.isAllowed) ? 'Yes' : 'No'),
      cell: ({ row }) => (
        <CommonSwitch
          name={`chkAllowUser${idToText(row.original.userId)}`}
          label={`Allow ${row.original.fullName}`}
          hideLabel
          checked={changes.get(row.original.userId) ?? row.original.isAllowed}
          disabled={!access.canWrite}
          onCheckedChange={(checked) => { handleToggle(row.original, checked) }}
        />
      ),
    },
  ], [changes, access.canWrite])
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={AI_CUSTOMER_PATHS.list} replace />

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnBackToAICustomers" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(AI_CUSTOMER_PATHS.list) }}>Back To AI Customers</Button>}
      />
      <Show when={account}>
        <Grid cols={3}>
          <Fact id="txtCustomerName" label="Customer" value={account?.tenantName} />
          <Fact id="txtCustomerType" label="Type" value={account ? aiCustomerTenantTypeLabel(account.tenantType) : undefined} />
          <Fact id="txtAllowAllUsers" label="Allow All Users" value={account?.allowAllUsers ? 'Yes' : 'No'} />
        </Grid>
      </Show>
      <Show when={account?.allowAllUsers}>
        <Alert tone="info" title={PAGE_TITLE}>Every user of this customer is allowed. The switches below are kept for when Allow All Users is turned off on the customer form.</Alert>
      </Show>
      <Show when={customer.error ?? error ?? allowed.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(customer.error ?? error ?? allowed.error)}</Alert>
      </Show>
      <Form id="formAICustomerUsers" readOnly={!access.canWrite} dirty={changes.size > 0} submitting={save.isPending} onSubmit={(e) => { e.preventDefault(); handleSave() }}>
        <DataTable
          id="tblAICustomerUsers"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => idToText(row.userId)}
          loading={isLoading || isFetching}
          emptyTitle="No Users Found"
          emptyDescription="Try a different search."
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
          footer={(
            <FormActions variant="footer">
              <Show when={access.canWrite}>
                <Button startIcon={<Icon as={Save} />} id="btnSaveAICustomerUsers" type="submit" variant="primary" loading={save.isPending} disabled={changes.size === 0 || allowed.data === undefined}>Save</Button>
              </Show>
              <Button startIcon={<Icon as={X} />} id="btnCancelAICustomerUsers" variant="outline" onClick={handleCancel} disabled={changes.size === 0 || save.isPending}>Cancel</Button>
            </FormActions>
          )}
        />
      </Form>
    </Stack>
  )
  //#endregion
}
