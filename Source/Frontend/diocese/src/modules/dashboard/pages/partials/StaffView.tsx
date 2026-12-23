import { BarChartCard } from '@app/components/charts'
import { Briefcase, Church, Users } from '@app/components/icons/fontAwesome'
import { Grid, Stack } from '@app/components/layout'
import { Icon } from '@app/components/ui'
import { KpiCard } from '@app/components/workspace'
import type { HealthClergyPeople } from '../../types/HealthDashboard.types'
import { formatCount } from '../../utils/dashboardUtils'
import { toDatums } from '../../utils/healthDashboardUtils'

export interface StaffViewProps {
  staff: HealthClergyPeople['staff']
}

/** Staff: the lay and clerical staff of the diocese, the diocesan office against the parishes, and the office staff by department. */
export function StaffView({ staff }: StaffViewProps) {
  //#region Render
  return (
    <Stack gap={3}>
      <Grid cols={3} gap={3}>
        <KpiCard id="crdStaffTotal" label="Total Staff" value={formatCount(staff.total)} zero={staff.total === 0} icon={<Icon as={Users} />} tone="primary" />
        <KpiCard id="crdStaffOffice" label="Diocesan Office" value={formatCount(staff.diocesanOffice)} zero={staff.diocesanOffice === 0} icon={<Icon as={Briefcase} />} tone="info" />
        <KpiCard id="crdStaffParish" label="Parish Staff" value={formatCount(staff.parish)} zero={staff.parish === 0} icon={<Icon as={Church} />} tone="secondary" />
      </Grid>
      <BarChartCard title="Diocesan Office Staff By Department" data={toDatums(staff.byDepartment)} height={150} emptyTitle="No Staff Recorded" />
    </Stack>
  )
  //#endregion
}
