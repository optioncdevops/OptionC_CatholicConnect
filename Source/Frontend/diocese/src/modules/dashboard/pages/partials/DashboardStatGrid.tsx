import { BookOpen, Briefcase, Church, GraduationCap, HandHeart, House, Landmark, Map, UserRound, Users, UsersRound, type LucideIcon } from 'lucide-react'
import { Grid, Heading, Stack, StatCard } from '@app/components/layout'
import { Icon } from '@app/components/ui'
import type { DashboardCounts, DashboardStatGroup } from '../../types/Dashboard.types'

const STAT_ICONS: Record<keyof DashboardCounts, LucideIcon> = {
  parishes: Church,
  missionParishes: House,
  vicariates: Map,
  pastors: UserRound,
  staff: Briefcase,
  religiousMen: Users,
  religiousWomen: UsersRound,
  seminarians: GraduationCap,
  institutes: Landmark,
  ministryBodies: HandHeart,
  programs: BookOpen,
  families: House,
  members: Users,
}

export interface DashboardStatGridProps {
  groups: DashboardStatGroup[]
}

/** The count cards of the dashboard (the shared `StatCard`), in groups; a card whose module exists opens it. */
export function DashboardStatGrid({ groups }: DashboardStatGridProps) {
  //#region Render
  return (
    <Stack gap={5}>
      {groups.map((group) => (
        <Stack key={group.title} gap={2}>
          <Heading level={4}>{group.title}</Heading>
          <Grid cols={group.stats.length === 5 ? 'kpi-5' : 'kpi'}>
            {group.stats.map((stat) => (
              <StatCard key={stat.key} id={`lnkStat${stat.key.charAt(0).toUpperCase()}${stat.key.slice(1)}`} to={stat.to} label={stat.label} value={stat.value} muted={stat.value === '0' || stat.value === '-'} icon={<Icon as={STAT_ICONS[stat.key]} size="lg" />} />
            ))}
          </Grid>
        </Stack>
      ))}
    </Stack>
  )
  //#endregion
}
