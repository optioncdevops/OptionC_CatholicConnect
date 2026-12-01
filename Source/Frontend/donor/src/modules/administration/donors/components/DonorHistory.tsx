import { Fact, Grid } from '@app/components/layout'
import { formatDate } from '@app/utilities/dateFormat'
import type { DonorProfile } from '../types/Donor.types'

/** My History of a donor (legacy texts from the API): who referred the donor, when and through what, and the first sign-in. Read-only. */
export function DonorHistory({ donor }: { donor: DonorProfile }) {
  return (
    <Grid cols={4}>
      <Fact id="txtReferredBy" label="Referred By" value={donor.referredBy} />
      <Fact id="txtReferredOn" label="Referred On" value={formatDate(donor.referredOn)} />
      <Fact id="txtReferredThrough" label="Referred Through" value={donor.referredThrough} />
      <Fact id="txtJoinedOn" label="Joined On" value={formatDate(donor.joinedOn)} />
    </Grid>
  )
}
