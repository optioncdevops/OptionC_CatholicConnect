import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AreaChartCard, BarChartCard, DonutChartCard } from '@app/components/charts'
import { DataTable } from '@app/components/dataTable'
import { Grid, Stack } from '@app/components/layout'
import { Alert, PageSpinner, SecondaryCard, SegmentedControl } from '@app/components/ui'
import { useHealthInstitutions } from '../../hooks/useHealthDashboard'
import type { HealthCompareMode, SchoolLevelRow } from '../../types/HealthDashboard.types'
import { formatCount } from '../../utils/dashboardUtils'
import { toDatums } from '../../utils/healthDashboardUtils'
import { HealthKpiGrid } from './HealthKpiGrid'
import { InstitutionDirectoryView } from './InstitutionDirectoryView'

type InstitutionView = 'overview' | 'directory' | 'schools'

const VIEWS = [
  { key: 'overview', id: 'segInstitutionsOverview', label: 'Overview' },
  { key: 'directory', id: 'segInstitutionsDirectory', label: 'Institution Directory' },
  { key: 'schools', id: 'segInstitutionsSchools', label: 'School Trends' },
] as const

export interface InstitutionsSchoolsTabProps {
  compareMode: HealthCompareMode
  pageTitle: string
}

/**
 * Institutions & Schools: the key figures (institutions, Catholic schools, students, teachers, healthcare, charities) with the institutions by type, the directory of institutions with the history of each, and the
 * school trends (enrolment by year and the schools by level).
 */
export function InstitutionsSchoolsTab({ compareMode, pageTitle }: InstitutionsSchoolsTabProps) {
  //#region States
  const [view, setView] = useState<InstitutionView>('overview')
  //#endregion

  //#region Hooks
  const result = useHealthInstitutions(true)
  //#endregion

  //#region Columns
  const levelColumns = useMemo<ColumnDef<SchoolLevelRow>[]>(() => [
    { id: 'level', header: 'Level', accessorKey: 'level' },
    { id: 'schools', header: 'Schools', accessorKey: 'schools' },
    { id: 'students', header: 'Students', accessorFn: (row) => formatCount(row.students) },
    { id: 'teachers', header: 'Teachers', accessorFn: (row) => formatCount(row.teachers) },
  ], [])
  //#endregion

  //#region Render
  const data = result.data
  return (
    <Stack gap={3}>
      <SegmentedControl id="segInstitutionsView" label="Institutions View" items={[...VIEWS]} value={view} onChange={setView} />
      {result.isError ? <Alert tone="danger" title={pageTitle}>{errorMessage(result.error)}</Alert> : null}
      {result.isLoading ? <PageSpinner /> : null}
      {data && view === 'overview' ? (
        <Stack gap={3}>
          <HealthKpiGrid kpis={data.kpis} compareMode={compareMode} />
          <Grid cols={2} gap={3}>
            <BarChartCard title="Institutions By Type" data={toDatums(data.byType)} height={150} emptyTitle="No Institutions Yet" />
            <DonutChartCard title="Students By Level" data={data.byLevel.map((row) => ({ name: row.level, value: row.students }))} totalLabel="Students" height={150} emptyTitle="No Schools Yet" />
          </Grid>
        </Stack>
      ) : null}
      {view === 'directory' ? <InstitutionDirectoryView pageTitle={pageTitle} /> : null}
      {data && view === 'schools' ? (
        <Grid cols="2-1" gap={3}>
          <AreaChartCard title="Students Enrolled By Year" data={data.enrolmentByYear.map((row) => ({ name: String(row.year), value: row.students }))} height={170} emptyTitle="No Enrolment Recorded" />
          <SecondaryCard title="Schools By Level">
            <DataTable id="tblSchoolLevels" level="secondary" embedded columns={levelColumns} data={data.byLevel} getRowId={(row) => row.level} searchable={false} hidePrint columnMenu={false} initialPageSize={5} emptyTitle="No Schools Yet" />
          </SecondaryCard>
        </Grid>
      ) : null}
    </Stack>
  )
  //#endregion
}
