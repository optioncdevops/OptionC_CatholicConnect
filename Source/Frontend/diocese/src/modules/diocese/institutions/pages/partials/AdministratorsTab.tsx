import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useInstitutionAdministrators } from '../../hooks/useInstitutions'
import type { InstitutionAdministrator } from '../../types/Institution.types'

export interface AdministratorsTabProps {
  institutionId: number
  pageTitle: string
}

/** The Administrators tab: who looks after the institution as Admin (decision IN8), with the job role, since when and whether the sign-in account exists yet (phase IN2). */
export function AdministratorsTab({ institutionId, pageTitle }: AdministratorsTabProps) {
  //#region Hooks
  const { data, isLoading, isFetching, error } = useInstitutionAdministrators(institutionId)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InstitutionAdministrator>[]>(() => [
    { id: 'name', header: 'Name', accessorFn: (row) => joinFilled([row.firstName, row.lastName], ' ') },
    { id: 'email', header: 'Email', accessorFn: (row) => row.email ?? '-' },
    { id: 'jobRole', header: 'Job Role', accessorKey: 'jobRoleName' },
    { id: 'since', header: 'Since', accessorFn: (row) => formatDate(row.dateFrom) },
    {
      id: 'account',
      header: 'Sign-In',
      accessorFn: (row) => (row.hasAccount ? 'Account Created' : 'Not Invited Yet'),
      cell: ({ row }) => <Badge tone={row.original.hasAccount ? 'success' : 'warning'} dot>{row.original.hasAccount ? 'Account Created' : 'Not Invited Yet'}</Badge>,
    },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblInstitutionAdministrators"
        level="secondary"
        columns={columns}
        data={data ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchable={false}
        emptyTitle="No Administrators Yet"
        emptyDescription="The first administrator is given when the institution is added."
      />
    </Stack>
  )
  //#endregion
}
