import { useMemo } from 'react'
import { Church, Landmark, School, UserRound } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Grid, Heading, PageHeader, Show, Stack, StatCard, WelcomeBanner } from '@app/components/layout'
import { Alert, Button, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { intToText } from '@app/utilities/valueConvert'
import { useDashboardSummary, useInstitutionSummary } from '../hooks/useDashboard'
import type { DashboardCount, InstitutionDioceseCount } from '../types/Dashboard.types'
import { DASHBOARD_CUSTOMERS_TYPES, INSTITUTIONS_PATH, dashboardTypeLabel } from '../utils/dashboardUtils'

const PAGE_TITLE = 'Dashboard'

/**
 * The landing page of the Parish Acutis app: the number of dioceses and of parishes, each with the split by category (Active, Non - Active and
 * Former Diocese or Parish, Temporarily Closed), read in one call; and, for a role that may read the Institutions page, the figures of the institution
 * register of every diocese (totals, per owner kind, the dioceses with the most institutions; Institutions phase IN4). It links to the profile page
 * (`/profile`), because the account menu of the layout is shared code that has no Profile entry.
 */
export default function DashboardPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, error } = useDashboardSummary()
  const institutionAccess = useFeatureAccess(INSTITUTIONS_PATH)
  const institutions = useInstitutionSummary(institutionAccess.canRead)
  //#endregion

  //#region Handlers
  const openProfile = () => { void navigate('/profile') }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InstitutionDioceseCount>[]>(() => [
    { id: 'diocese', header: 'Diocese', accessorKey: 'dioceseName' },
    { id: 'institutionCount', header: 'Institutions', accessorKey: 'institutionCount' },
  ], [])
  //#endregion

  //#region Render
  const sections: { id: string; title: string; noun: string; icon: typeof Landmark; count: DashboardCount | undefined }[] = [
    { id: 'Dioceses', title: 'Dioceses', noun: 'Diocese', icon: Landmark, count: data?.dioceses },
    { id: 'Parishes', title: 'Parishes', noun: 'Parish', icon: Church, count: data?.parishes },
  ]

  return (
    <Stack gap={6}>
      <PageHeader
        title={PAGE_TITLE}
        actions={<Button id="btnMyProfile" variant="outline" startIcon={<Icon as={UserRound} />} onClick={openProfile}>My Profile</Button>}
      />
      <WelcomeBanner description="Choose a page from the menu to get started." />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {sections.map((section) => (
        <PrimaryCard key={section.id} id={`section${section.id}`}>
          <Stack gap={4}>
            <Heading level={3}>{section.title}</Heading>
            <Show when={isLoading} fallback={
              <Grid cols="kpi-5">
                <StatCard id={`txt${section.id}Total`} label={`Total ${section.title}`} value={intToText(section.count?.total)} icon={<Icon as={section.icon} />} muted={!section.count?.total} />
                {DASHBOARD_CUSTOMERS_TYPES.map((type) => (
                  <StatCard key={type.key} id={`txt${section.id}${type.key}`} label={dashboardTypeLabel(type, section.noun)} value={intToText(section.count?.[type.key])} tone={type.tone} muted={!section.count?.[type.key]} />
                ))}
              </Grid>
            }>
              <Skeleton height="lg" />
            </Show>
          </Stack>
        </PrimaryCard>
      ))}
      <Show when={institutionAccess.canRead}>
        <PrimaryCard id="cardInstitutionSummary" title="Institutions">
          <Show when={institutions.error}>
            <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(institutions.error)}</Alert>
          </Show>
          <Show when={institutions.isLoading}>
            <Skeleton />
          </Show>
          <Show when={institutions.data}>
            <Stack gap={4}>
              <Grid cols="kpi">
                <StatCard id="lnkStatInstitutions" label="Total Institutions" value={intToText(institutions.data?.totalCount)} icon={<Icon as={School} />} to={INSTITUTIONS_PATH} />
                <StatCard id="txtStatInstitutionsActive" label="Active" value={intToText(institutions.data?.activeCount)} tone="primary" />
                <StatCard id="txtStatInstitutionsClosed" label="Closed" value={intToText(institutions.data?.closedCount)} tone="warning" muted={institutions.data?.closedCount === 0} />
                <StatCard id="txtStatInstitutionDioceses" label="Dioceses With Institutions" value={intToText(institutions.data?.dioceseCount)} tone="info" />
              </Grid>
              <Grid cols="kpi">
                {(institutions.data?.ownerKinds ?? []).map((kind) => (
                  <StatCard key={kind.sponsorKind} id={`txtStatOwnerKind${intToText(kind.sponsorKind)}`} label={`Owned By ${kind.name}`} value={intToText(kind.institutionCount)} muted={kind.institutionCount === 0} />
                ))}
              </Grid>
              <DataTable
                id="tblTopDioceses"
                columns={columns}
                data={institutions.data?.topDioceses ?? []}
                getRowId={(row) => String(row.dioceseId)}
                searchable={false}
                emptyTitle="No Institutions Yet"
                emptyDescription="No diocese has an institution in the register."
              />
            </Stack>
          </Show>
        </PrimaryCard>
      </Show>
    </Stack>
  )
  //#endregion
}
