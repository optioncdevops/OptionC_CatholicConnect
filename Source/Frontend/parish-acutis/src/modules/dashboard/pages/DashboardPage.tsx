import { useMemo } from 'react'
import { LayoutDashboard, School, UserRound } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Grid, PageHeader, Show, StatCard, Stack, WelcomeBanner } from '@app/components/layout'
import { Alert, Button, PrimaryCard, EmptyState, Icon, Skeleton } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { intToText } from '@app/utilities/valueConvert'
import { useInstitutionSummary } from '../hooks/useDashboard'
import type { InstitutionDioceseCount } from '../types/Dashboard.types'
import { INSTITUTIONS_PATH } from '../utils/dashboardUtils'

const PAGE_TITLE = 'Dashboard'

/**
 * The landing page of the Parish Acutis app: a welcome banner, a link to the profile (`/profile`, because the account menu of the layout is shared code that has
 * no Profile entry) and, for a role that may read the Institutions page, the figures of the institution register of every diocese (totals, per owner kind, the
 * dioceses with the most institutions; Institutions phase IN4). Without that right no figure is read.
 */
export default function DashboardPage() {
  //#region Hooks
  const navigate = useNavigate()
  const institutionAccess = useFeatureAccess(INSTITUTIONS_PATH)
  const summary = useInstitutionSummary(institutionAccess.canRead)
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
  return (
    <Stack gap={6}>
      <PageHeader
        title={PAGE_TITLE}
        actions={<Button id="btnMyProfile" variant="outline" startIcon={<Icon as={UserRound} />} onClick={openProfile}>My Profile</Button>}
      />
      <WelcomeBanner description="Choose a page from the menu to get started." />
      <Show when={!institutionAccess.canRead}>
        <PrimaryCard>
          <EmptyState icon={<Icon as={LayoutDashboard} size="lg" />} title="No Figures Yet" description="This dashboard shows no figures for your role. Use the menu to open a page, or open your profile." />
        </PrimaryCard>
      </Show>
      <Show when={institutionAccess.canRead}>
        <PrimaryCard id="cardInstitutionSummary" title="Institutions">
          <Show when={summary.error}>
            <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(summary.error)}</Alert>
          </Show>
          <Show when={summary.isLoading}>
            <Skeleton />
          </Show>
          <Show when={summary.data}>
            <Stack gap={4}>
              <Grid cols="kpi">
                <StatCard id="lnkStatInstitutions" label="Total Institutions" value={intToText(summary.data?.totalCount)} icon={<Icon as={School} />} to={INSTITUTIONS_PATH} />
                <StatCard id="txtStatInstitutionsActive" label="Active" value={intToText(summary.data?.activeCount)} tone="primary" />
                <StatCard id="txtStatInstitutionsClosed" label="Closed" value={intToText(summary.data?.closedCount)} tone="warning" muted={summary.data?.closedCount === 0} />
                <StatCard id="txtStatInstitutionDioceses" label="Dioceses With Institutions" value={intToText(summary.data?.dioceseCount)} tone="info" />
              </Grid>
              <Grid cols="kpi">
                {(summary.data?.ownerKinds ?? []).map((kind) => (
                  <StatCard key={kind.sponsorKind} id={`txtStatOwnerKind${intToText(kind.sponsorKind)}`} label={`Owned By ${kind.name}`} value={intToText(kind.institutionCount)} muted={kind.institutionCount === 0} />
                ))}
              </Grid>
              <DataTable
                id="tblTopDioceses"
                columns={columns}
                data={summary.data?.topDioceses ?? []}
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
