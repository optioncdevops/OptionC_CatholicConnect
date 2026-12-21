import { useMemo } from 'react'
import { Building2, GraduationCap, Share2, Users } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Icon, SecondaryCard, Skeleton } from '@app/components/ui'
import { MetricList, type MetricItem } from '@app/components/workspace'
import { intToText } from '@app/utilities/valueConvert'
import { useCatholicSchoolList } from '../hooks/useCatholicSchools'
import type { CatholicSchool } from '../types/CatholicSchool.types'
import { CATHOLIC_SCHOOL_PATHS } from '../utils/catholicSchoolUtils'

const PAGE_TITLE = 'Catholic Schools'

/**
 * The Catholic schools of the diocese from the legacy school system (legacy `/catholic-school-list`; menu "Catholic Schools", feature 47):
 * one page panel with the four totals (whole numbers) and the school list. The legacy API sends the whole list, so the table pages, sorts and
 * searches in the browser. Grades and students show only for an OptionC school that shares its data with the diocese. A row opens the school's details.
 */
export default function CatholicSchoolListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, isFetching, error } = useCatholicSchoolList()
  //#endregion

  //#region Functions
  const summary = data?.summary
  const metrics = useMemo<MetricItem[]>(() => (summary ? [
    { key: 'totalSchools', label: 'Total Schools', icon: <Icon as={Building2} />, display: intToText(summary.totalSchools), zero: summary.totalSchools === 0 },
    { key: 'optionCSchools', label: 'Schools Using OptionC', icon: <Icon as={GraduationCap} />, display: `${intToText(summary.totalOptionCCustomer)} / ${intToText(summary.totalSchools)}`, zero: summary.totalOptionCCustomer === 0 },
    { key: 'sharingSchools', label: 'Schools Sharing Data', icon: <Icon as={Share2} />, display: `${intToText(summary.totalSharing)} / ${intToText(summary.totalSchools)}`, zero: summary.totalSharing === 0 },
    { key: 'currentStudents', label: 'Current Students', icon: <Icon as={Users} />, display: intToText(summary.totalStudents), zero: summary.totalStudents === 0 },
  ] : []), [summary])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CatholicSchool>[]>(() => [
    { id: 'id', header: 'School Id', accessorKey: 'id' },
    { id: 'name', header: 'School Name', accessorKey: 'name' },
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
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <PagePanel>
        <SecondaryCard id="sectionCatholicSchoolSummary" title="Summary" printHidden>
          {isLoading || !summary ? <Skeleton height="md" /> : <MetricList id="lstCatholicSchoolSummary" items={metrics} />}
        </SecondaryCard>
        <DataTable
          id="tblCatholicSchools"
          level="secondary"
          columns={columns}
          data={data?.schools ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          exportFileName="catholic-schools"
          onRowClick={(row) => { void navigate(CATHOLIC_SCHOOL_PATHS.details, { state: { id: row.id } }) }}
          emptyTitle="No Catholic Schools"
          emptyDescription="The school system lists no Catholic school for this diocese."
        />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
