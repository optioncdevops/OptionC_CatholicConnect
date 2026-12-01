import { Fact, Grid } from '@app/components/layout'
import { PrimaryCard } from '@app/components/ui'
import type { CheckInAttendee } from '../../types/CheckIn.types'
import { attendeeNameText, checkedInAtText } from '../../utils/checkInUtils'

export interface LastCheckInCardProps {
  /** The attendee the API just checked in; nothing is shown without one. */
  attendee: CheckInAttendee | null
}

/** The last attendee checked in on this page (by the scan box or a row action): the name, the ticket, the code and the time stay on screen until the next check-in, so the door staff can confirm the person after the message has gone. */
export function LastCheckInCard({ attendee }: LastCheckInCardProps) {
  //#region Render
  if (!attendee) return null
  return (
    <PrimaryCard title="Last Checked In">
      <Grid cols={4}>
        <Fact id="txtLastCheckInName" label="Name" value={attendeeNameText(attendee)} />
        <Fact id="txtLastCheckInTicket" label="Ticket" value={attendee.ticketName} />
        <Fact id="txtLastCheckInCode" label="Attendee Code" value={attendee.attendeeCode} />
        <Fact id="txtLastCheckInTime" label="Check-In Time" value={checkedInAtText(attendee)} />
      </Grid>
    </PrimaryCard>
  )
  //#endregion
}
