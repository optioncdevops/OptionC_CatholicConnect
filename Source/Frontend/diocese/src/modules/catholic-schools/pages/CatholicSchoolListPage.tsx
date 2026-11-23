import { useMemo } from 'react'
import { Building2, GraduationCap, Share2, Users } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Grid, PageHeader, Show, Stack, StatCard } from '@app/components/layout'
import { Alert, Icon, Skeleton } from '@app/components/ui'
import { formatAmount } from '@app/utilities/format'
import { useCatholicSchoolList } from '../hooks/useCatholicSchools'
import type { CatholicSchool } from '../types/CatholicSchool.types'
import { CATHOLIC_SCHOOL_PATHS } from '../utils/catholicSchoolUtils'

const PAGE_TITLE = 'Catholic Schools'

/**
 * The Catholic schools of the diocese from the legacy school system (legacy `/catholic-school-list`; menu "Catholic Schools", feature 47):
 * the four totals and the school list. The legacy API sends the whole list, so the table pages, sorts and searches in the browser. Grades
 * and students show only for an OptionC school that shares its data with the diocese. A row opens the school's details.
 */
export default function CatholicSchoolListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, isFetching, error } = useCatholicSchoolList()
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CatholicSchool>[]>(() => [
    { id: 'id', header: 'Id', accessorKey: 'id' },
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'principal', header: 'Principal', accessorKey: 'principal' },
    { id: 'street', header: 'Address', accessorKey: 'street' },
    { id: 'city', header: 'City', accessorKey: 'city' },
    { id: 'state', header: 'State', accessorKey: 'state' },
    { id: 'zip', header: 'Zip', accessorKey: 'zip' },
    { id: 'phone', header: 'Phone', accessorKey: 'phone', enableSorting: false },
    { id: 'grades', header: 'Grades', accessorKey: 'grades', enableSorting: false },
    { id: 'enrollment', header: 'Students', accessorFn: (school) => school.enrollment ?? '', meta: { align: 'right' } },
    { id: 'isOptionCCustomer', header: 'OptionC Customer', accessorFn: (school) => (school.isOptionCCustomer ? 'Yes' : 'No') },
    { id: 'sharesData', header: 'Shares Data', accessorFn: (school) => (school.sharesData ? 'Yes' : 'No') },
  ], [])
  //#endregion

  //#region Render
  const summary = data?.summary
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Grid cols={4}>
        {isLoading || !summary ? (
          <>
            <Skeleton height="lg" />
            <Skeleton height="lg" />
            <Skeleton height="lg" />
            <Skeleton height="lg" />
          </>
        ) : (
          <>
            <StatCard label="Total Schools" value={formatAmount(summary.totalSchools)} icon={<Icon as={Building2} size="lg" />} />
            <StatCard label="Schools Using OptionC" value={`${formatAmount(summary.totalOptionCCustomer)} / ${formatAmount(summary.totalSchools)}`} icon={<Icon as={GraduationCap} size="lg" />} tone="info" />
            <StatCard label="Schools Sharing Data" value={`${formatAmount(summary.totalSharing)} / ${formatAmount(summary.totalSchools)}`} icon={<Icon as={Share2} size="lg" />} tone="warning" />
            <StatCard label="Current Students" value={formatAmount(summary.totalStudents)} icon={<Icon as={Users} size="lg" />} />
          </>
        )}
      </Grid>
      <DataTable
        id="tblCatholicSchools"
        columns={columns}
        data={data?.schools ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name, principal or city..."
        exportFileName="catholic-schools"
        onRowClick={(row) => { void navigate(CATHOLIC_SCHOOL_PATHS.details, { state: { id: row.id } }) }}
        emptyTitle="No Catholic Schools"
        emptyDescription="The school system lists no Catholic school for this diocese."
      />
    </Stack>
  )
  //#endregion
}
