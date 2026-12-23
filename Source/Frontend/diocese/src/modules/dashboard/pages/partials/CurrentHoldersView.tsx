import { Grid, ProfileTile, Text } from '@app/components/layout'
import { Avatar, SecondaryCard } from '@app/components/ui'
import { avatarName } from '../../utils/healthDashboardUtils'
import { formatDate } from '@app/utilities/dateFormat'
import type { LeadershipCurrentHolder } from '../../types/HealthDashboard.types'

export interface CurrentHoldersViewProps {
  holders: LeadershipCurrentHolder[]
}

/**
 * The current office holders of the diocese as profile cards, three to a row: the photo, the name and the designation, then the basic details (since when, who appointed).
 */
export function CurrentHoldersView({ holders }: CurrentHoldersViewProps) {
  //#region Render
  // Only an office with an appointment on record is shown; a holder who is only named on Diocese Details has no appointment details to show.
  const appointed = holders.filter((holder) => holder.recorded)
  return (
    <SecondaryCard title="Current Office Holders">
      {appointed.length === 0 ? <Text tone="muted">No appointments are on record yet.</Text> : null}
      <Grid cols={3} gap={3}>
        {appointed.map((holder) => {
          const name = holder.personName ?? 'Person Not Shown'
          return (
            <ProfileTile
              key={`${holder.designation}-${String(holder.personId)}`}
              id={`cardHolder${holder.designation.replaceAll(' ', '')}`}
              name={name}
              subtitle={holder.designation}
              avatar={<Avatar name={avatarName(name)} src={holder.photoUrl ?? undefined} size="xl" />}
              facts={[
                { label: 'Since', value: holder.startsOn ? formatDate(holder.startsOn) : null },
                { label: 'Appointed By', value: holder.appointmentAuthority },
              ]}
            />
          )
        })}
      </Grid>
    </SecondaryCard>
  )
  //#endregion
}
