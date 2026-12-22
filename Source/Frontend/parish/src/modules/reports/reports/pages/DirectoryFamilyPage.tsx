import { useMemo } from 'react'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Fact, Grid, PageHeader, Stack } from '@app/components/layout'
import { Alert, Badge, Button, PrimaryCard, Icon, PageSpinner } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useDirectoryFamily } from '../hooks/useReports'
import type { DirectoryFamilyMember } from '../types/Report.types'
import { REPORT_PATHS, familyIdFromState, genderText, statusText } from '../utils/reportUtils'

const PAGE_TITLE = 'Family Members'

/**
 * The members of one family of the Member Directory (`/directory-family`, the family id in `location.state`; legacy `familymember/:familyId`, which listed any
 * parish's family and was titled "Pastor Details"): the family and its live members, the head first. A family of another parish is not found.
 */
export default function DirectoryFamilyPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const id = familyIdFromState(location.state)
  const family = useDirectoryFamily(id)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DirectoryFamilyMember>[]>(() => [
    { id: 'code', header: 'Code', accessorKey: 'code' },
    { id: 'name', header: 'Member Name', accessorKey: 'name', cell: ({ row }) => (row.original.isHead ? <Badge tone="primary">{row.original.name}</Badge> : row.original.name) },
    { id: 'relationship', header: 'Relationship', accessorKey: 'relationship' },
    { id: 'dateOfBirth', header: 'Date Of Birth', accessorFn: (row) => formatDate(row.dateOfBirth) },
    { id: 'gender', header: 'Gender', accessorFn: (row) => genderText(row.gender) },
    { id: 'mobile', header: 'Mobile Number', accessorKey: 'mobile' },
    { id: 'email', header: 'Email', accessorFn: (row) => row.email ?? '' },
    { id: 'status', header: 'Status', accessorFn: (row) => statusText(row.isActive) },
  ], [])
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={REPORT_PATHS.directory} replace />
  if (family.isLoading) return <PageSpinner />

  const back = <Button id="btnBackToDirectory" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(REPORT_PATHS.directory) }}>Back</Button>
  if (family.error || !family.data)
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(family.error)}</Alert>
      </Stack>
    )

  const { data } = family
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
      <PrimaryCard title="Family Details">
        <Grid cols={4}>
          <Fact id="txtFamilyCode" label="Family Code" value={data.code} />
          <Fact id="txtFamilyName" label="Family Name" value={data.name} />
          <Fact id="txtFamilyHead" label="Head Of Family" value={data.headName ?? undefined} />
          <Fact id="txtFamilyStatus" label="Status" value={statusText(data.isActive)} />
          <Fact id="txtFamilyPhone" label="Home Phone" value={data.homePhone} />
          <Fact id="txtFamilyEmail" label="Email" value={data.email} />
          <Fact id="txtFamilyRegistered" label="Registered Date" value={formatDate(data.registeredOn)} />
        </Grid>
      </PrimaryCard>
      <DataTable
        id="tblFamilyMembers"
        columns={columns}
        data={data.members}
        getRowId={(row) => String(row.id)}
        searchable={false}
        columnMenu={false}
        emptyTitle="No Members Found"
        emptyDescription="This family has no live member."
      />
    </Stack>
  )
  //#endregion
}
