import { useMemo } from 'react'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AreaChartCard } from '@app/components/charts'
import { DataTable } from '@app/components/dataTable'
import { Fact, Grid, PageHeader, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, EmptyState, Icon, PageSpinner, PrimaryCard, Skeleton } from '@app/components/ui'
import { formatAmount } from '@app/utilities/format'
import { useCatholicSchoolDetails, useEnrollmentChart } from '../hooks/useCatholicSchools'
import type { GradeEnrollment } from '../types/CatholicSchool.types'
import { CATHOLIC_SCHOOL_PATHS, schoolIdFromState } from '../utils/catholicSchoolUtils'

const PAGE_TITLE = 'Catholic School Details'

/**
 * One Catholic school from the legacy school system (legacy `/catholic-schools-details`; here `/catholic-school-details` with the id in
 * `location.state`): its details, and for a school that shares its data with the diocese the enrolment per school year and the current
 * enrolment by grade. The legacy page drew the yearly chart for every school; it is now asked for only when the school shares its data.
 */
export default function CatholicSchoolDetailsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const schoolId = schoolIdFromState(useLocation().state)
  const { data, isLoading, error } = useCatholicSchoolDetails(schoolId)
  const sharesData = data?.school?.sharesData ?? false
  const chart = useEnrollmentChart(schoolId, sharesData)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<GradeEnrollment>[]>(() => [
    { id: 'name', header: 'Grade', accessorKey: 'name', enableSorting: false },
    { id: 'enrollment', header: 'Students', accessorKey: 'enrollment', enableSorting: false, meta: { align: 'right' } },
  ], [])
  //#endregion

  //#region Render
  if (schoolId === undefined) return <Navigate to={CATHOLIC_SCHOOL_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  if (error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
  const back = <Button id="btnBackToCatholicSchools" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(CATHOLIC_SCHOOL_PATHS.list) }}>Back</Button>
  const school = data?.school
  if (!school) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
        <EmptyState title="School Not Found" description="This school is not one of the diocese's schools in the school system." />
      </Stack>
    )
  }

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
      <Grid cols="2-1">
        <Stack gap={6}>
          <PrimaryCard title={school.name} actions={<Badge tone="primary">{String(school.id)}</Badge>}>
            <Grid cols={2}>
              <Fact id="factName" label="Name" value={school.name} />
              <Fact id="factPrincipal" label="Principal" value={school.principal} />
              <Fact id="factPhone" label="Phone" value={school.phone} />
              <Fact id="factFax" label="Fax" value={school.fax} />
              <Fact id="factOptionCCustomer" label="OptionC Customer" value={school.isOptionCCustomer ? 'Yes' : 'No'} />
              <Fact id="factSharesData" label="Shares Data With Diocese" value={school.sharesData ? 'Yes' : 'No'} />
            </Grid>
          </PrimaryCard>
          <PrimaryCard title="Address">
            <Grid cols={2}>
              <Fact id="factAddress" label="Address" value={school.street} />
              <Fact id="factCity" label="City" value={school.city} />
              <Fact id="factState" label="State" value={school.state} />
              <Fact id="factZip" label="Zip" value={school.zip} />
            </Grid>
          </PrimaryCard>
        </Stack>
        <Stack gap={6}>
          {sharesData ? (
            <>
              {chart.isLoading ? <Skeleton height="lg" /> : null}
              {chart.error ? <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(chart.error)}</Alert> : null}
              {chart.data ? (
                chart.data.length > 0
                  ? <AreaChartCard title="Enrollment" description="Students per school year" data={chart.data.map((year) => ({ name: year.year, value: year.students }))} />
                  : <EmptyState title="Enrollment" description="No enrollment trend data available." />
              ) : null}
              <PrimaryCard title="Current Enrollment" actions={<Badge tone="success">{formatAmount(data.totalEnrollment)}</Badge>} flush>
                <DataTable level="tertiary" id="tblGradeEnrollment" columns={columns} data={data.grades} getRowId={(row) => row.name} searchable={false} emptyTitle="No Students" emptyDescription="The school has no enabled student." />
              </PrimaryCard>
            </>
          ) : (
            <PrimaryCard title="Enrollment">
              <Text id="txtNotSharing" tone="muted">This school is not sharing their data with the Diocese.</Text>
            </PrimaryCard>
          )}
        </Stack>
      </Grid>
    </Stack>
  )
  //#endregion
}
